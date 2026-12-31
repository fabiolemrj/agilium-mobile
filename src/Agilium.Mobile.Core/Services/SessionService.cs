using System.Text.Json;
using Agilium.Mobile.Core.Models;
using Microsoft.Extensions.Logging;

namespace Agilium.Mobile.Core.Services;

public sealed class SessionService : ISessionService
{
    private readonly ISecureTokenStore _tokenStore;
    private readonly IClock _clock;
    private readonly ILogger<SessionService> _logger;
    private readonly object _gate = new();

    private SessionState? _current;
    private SessionEndReason? _lastEndReason;
    private bool _warningRaised;
    private int? _lastRemainingMinutes;

    public SessionService(ISecureTokenStore tokenStore, IClock clock, ILogger<SessionService> logger)
    {
        _tokenStore = tokenStore;
        _clock = clock;
        _logger = logger;
    }

    public SessionState? Current
    {
        get
        {
            lock (_gate)
            {
                return _current;
            }
        }
    }

    public bool IsAuthenticated => Current is not null;

    public SessionEndReason? LastEndReason
    {
        get
        {
            lock (_gate)
            {
                return _lastEndReason;
            }
        }
    }

    public TimeSpan? RemainingTime
    {
        get
        {
            var current = Current;
            return current is null ? null : current.ExpiresAtUtc - _clock.UtcNow;
        }
    }

    public bool IsExpiringSoon => RemainingTime is { } remaining && remaining <= SessionConstants.ExpiryWarningThreshold;

    public event EventHandler<SessionChangedEventArgs>? Changed;

    public event EventHandler<SessionExpiredEventArgs>? Expired;

    public event EventHandler<SessionExpirationStateEventArgs>? ExpirationStateChanged;

    public async Task<SessionState?> RestoreAsync(CancellationToken cancellationToken = default)
    {
        string? token;
        string? metadataJson;
        try
        {
            token = await _tokenStore.GetTokenAsync(ApiApplications.Manager, cancellationToken).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(token))
            {
                return null;
            }

            metadataJson = await _tokenStore.GetSessionMetadataAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            _logger.LogWarning("Falha ao ler a sessão armazenada ({ErrorType}); será solicitado novo login.", exception.GetType().Name);
            return null;
        }

        var jwt = JwtTokenReader.TryRead(token);
        var metadata = TryReadMetadata(metadataJson);

        if (jwt?.ExpiresAtUtc is null || metadata is null || jwt.ExpiresAtUtc <= _clock.UtcNow)
        {
            await ClearSecurelyAsync(cancellationToken).ConfigureAwait(false);
            lock (_gate)
            {
                _current = null;
                _warningRaised = false;
                _lastRemainingMinutes = null;
                _lastEndReason = SessionEndReason.Expired;
            }

            return null;
        }

        var permissions = ResolvePermissions(jwt, metadata.User);
        var state = new SessionState(token, metadata.User, metadata.Company, jwt.ExpiresAtUtc.Value, permissions);

        lock (_gate)
        {
            _current = state;
            _warningRaised = false;
            _lastRemainingMinutes = null;
            _lastEndReason = null;
        }

        RaiseChanged(state, null);
        return state;
    }

    public async Task<SessionState> StartSessionAsync(LoginOutcome outcome, CompanyOption company, CancellationToken cancellationToken = default)
    {
        if (!outcome.Succeeded || outcome.User is null || string.IsNullOrWhiteSpace(outcome.AccessToken))
        {
            throw new InvalidOperationException("O resultado do login não contém uma sessão válida.");
        }

        var jwt = JwtTokenReader.TryRead(outcome.AccessToken)
            ?? throw new InvalidOperationException("O token JWT recebido não pôde ser interpretado.");

        var expiresAt = jwt.ExpiresAtUtc ?? _clock.UtcNow.AddMinutes(15);
        var permissions = ResolvePermissions(jwt, outcome.User);
        var state = new SessionState(outcome.AccessToken, outcome.User, company, expiresAt, permissions);
        var metadata = JsonSerializer.Serialize(new PersistedSession(outcome.User, company), AuthService.JsonOptions);

        await _tokenStore.SaveTokenAsync(ApiApplications.Manager, outcome.AccessToken, cancellationToken).ConfigureAwait(false);
        await _tokenStore.SaveSessionMetadataAsync(metadata, cancellationToken).ConfigureAwait(false);

        lock (_gate)
        {
            _current = state;
            _warningRaised = false;
            _lastRemainingMinutes = null;
            _lastEndReason = null;
        }

        RaiseChanged(state, null);
        return state;
    }

    public async Task EndSessionAsync(SessionEndReason reason, CancellationToken cancellationToken = default)
    {
        SessionState? previous;
        lock (_gate)
        {
            previous = _current;
            _current = null;
            _warningRaised = false;
            _lastRemainingMinutes = null;
            _lastEndReason = reason;
        }

        await ClearSecurelyAsync(cancellationToken).ConfigureAwait(false);

        if (previous is not null)
        {
            RaiseChanged(null, reason);
        }
    }

    public async Task HandleUnauthorizedAsync(string application, CancellationToken cancellationToken = default)
    {
        if (!string.Equals(application, ApiApplications.Manager, StringComparison.OrdinalIgnoreCase))
        {
            // Token PDV tem ciclo proprio; a supervisao PDV (M2) trata a reautenticacao do seu token.
            await _tokenStore.ClearTokenAsync(application, cancellationToken).ConfigureAwait(false);
            return;
        }

        SessionState? previous;
        lock (_gate)
        {
            previous = _current;
            if (previous is null)
            {
                return;
            }

            _current = null;
            _warningRaised = false;
            _lastRemainingMinutes = null;
            _lastEndReason = SessionEndReason.Unauthorized;
        }

        await ClearSecurelyAsync(cancellationToken).ConfigureAwait(false);
        RaiseChanged(null, SessionEndReason.Unauthorized);
        RaiseExpired(SessionEndReason.Unauthorized, previous);
    }

    public async Task EvaluateExpiryAsync(CancellationToken cancellationToken = default)
    {
        var current = Current;
        if (current is null)
        {
            return;
        }

        var remaining = current.ExpiresAtUtc - _clock.UtcNow;
        if (remaining <= TimeSpan.Zero)
        {
            SessionState? previous;
            lock (_gate)
            {
                previous = _current;
                if (previous is null)
                {
                    return;
                }

                _current = null;
                _warningRaised = false;
                _lastRemainingMinutes = null;
                _lastEndReason = SessionEndReason.Expired;
            }

            await ClearSecurelyAsync(cancellationToken).ConfigureAwait(false);
            RaiseChanged(null, SessionEndReason.Expired);
            RaiseExpired(SessionEndReason.Expired, previous);
            return;
        }

        var minutes = (int)Math.Ceiling(remaining.TotalMinutes);
        var raiseState = false;
        var raiseWarning = false;
        lock (_gate)
        {
            if (_current is null)
            {
                return;
            }

            if (_lastRemainingMinutes != minutes)
            {
                _lastRemainingMinutes = minutes;
                raiseState = true;
            }

            if (remaining <= SessionConstants.ExpiryWarningThreshold && !_warningRaised)
            {
                _warningRaised = true;
                raiseState = true;
                raiseWarning = true;
            }
        }

        if (raiseWarning)
        {
            _logger.LogInformation("Sessão próxima de expirar: {Minutes} minuto(s) restante(s).", minutes);
        }

        if (raiseState)
        {
            ExpirationStateChanged?.Invoke(
                this,
                new SessionExpirationStateEventArgs(remaining, remaining <= SessionConstants.ExpiryWarningThreshold));
        }
    }

    public void AcknowledgeEndReason()
    {
        lock (_gate)
        {
            _lastEndReason = null;
        }
    }

    public bool HasPermission(string permission)
    {
        var current = Current;
        return current is not null && current.HasPermission(permission);
    }

    private static PersistedSession? TryReadMetadata(string? metadataJson)
    {
        if (string.IsNullOrWhiteSpace(metadataJson))
        {
            return null;
        }

        try
        {
            var metadata = JsonSerializer.Deserialize<PersistedSession>(metadataJson, AuthService.JsonOptions);
            return metadata is { User: not null, Company: not null } ? metadata : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static IReadOnlySet<string> ResolvePermissions(JwtPayload jwt, AuthenticatedUser user)
    {
        if (jwt.Permissions.Count > 0)
        {
            return jwt.Permissions;
        }

        return new HashSet<string>(user.Permissions.Where(static value => !string.IsNullOrWhiteSpace(value)), StringComparer.OrdinalIgnoreCase);
    }

    private async Task ClearSecurelyAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _tokenStore.ClearAllAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            _logger.LogWarning("Falha ao limpar o armazenamento seguro ({ErrorType}).", exception.GetType().Name);
        }
    }

    private void RaiseChanged(SessionState? session, SessionEndReason? reason) =>
        Changed?.Invoke(this, new SessionChangedEventArgs(session, reason));

    private void RaiseExpired(SessionEndReason reason, SessionState? previous) =>
        Expired?.Invoke(this, new SessionExpiredEventArgs(reason, previous));
}
