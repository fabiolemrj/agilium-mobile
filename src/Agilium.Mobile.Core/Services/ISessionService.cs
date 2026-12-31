using Agilium.Mobile.Core.Models;

namespace Agilium.Mobile.Core.Services;

public interface ISessionService
{
    SessionState? Current { get; }

    bool IsAuthenticated { get; }

    SessionEndReason? LastEndReason { get; }

    TimeSpan? RemainingTime { get; }

    bool IsExpiringSoon { get; }

    event EventHandler<SessionChangedEventArgs>? Changed;

    event EventHandler<SessionExpiredEventArgs>? Expired;

    event EventHandler<SessionExpirationStateEventArgs>? ExpirationStateChanged;

    Task<SessionState?> RestoreAsync(CancellationToken cancellationToken = default);

    Task<SessionState> StartSessionAsync(LoginOutcome outcome, CompanyOption company, CancellationToken cancellationToken = default);

    Task EndSessionAsync(SessionEndReason reason, CancellationToken cancellationToken = default);

    Task HandleUnauthorizedAsync(string application, CancellationToken cancellationToken = default);

    Task EvaluateExpiryAsync(CancellationToken cancellationToken = default);

    void AcknowledgeEndReason();

    bool HasPermission(string permission);
}
