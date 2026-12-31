using Agilium.Mobile.Core.Models;
using Agilium.Mobile.Core.Services;
using Microsoft.Extensions.Logging;

namespace Agilium.Mobile;

public partial class AppShell : Shell
{
    private readonly ISessionService _sessionService;
    private readonly INavigationService _navigation;
    private readonly IBiometricService _biometrics;
    private readonly ILocalPreferences _localPreferences;
    private readonly ILogger<AppShell> _logger;

    public AppShell(
        ISessionService sessionService,
        INavigationService navigation,
        IBiometricService biometrics,
        ILocalPreferences localPreferences,
        ILogger<AppShell> logger)
    {
        InitializeComponent();
        _sessionService = sessionService;
        _navigation = navigation;
        _biometrics = biometrics;
        _localPreferences = localPreferences;
        _logger = logger;

        _sessionService.Changed += OnSessionChanged;
        Loaded += OnLoaded;
        ApplyTabPermissions(null);
    }

    private async void OnLoaded(object? sender, EventArgs e)
    {
        Loaded -= OnLoaded;
        try
        {
            var restored = await _sessionService.RestoreAsync();
            if (restored is not null && await RequiresBiometricUnlockAsync())
            {
                var result = await _biometrics.AuthenticateAsync("Agilium Mobile", "Desbloqueie para acessar os dados da empresa.");
                if (result != BiometricAuthResult.Succeeded)
                {
                    await _sessionService.EndSessionAsync(SessionEndReason.UserRequested);
                    restored = null;
                }
            }

            ApplyTabPermissions(restored);
            if (restored is not null)
            {
                await _navigation.GoToMainAsync();
            }
            else
            {
                await _navigation.GoToLoginAsync();
            }
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Falha ao iniciar a sessão do aplicativo.");
            await _navigation.GoToLoginAsync();
        }
    }

    private async Task<bool> RequiresBiometricUnlockAsync()
    {
        var enabled = string.Equals(
            _localPreferences.GetString(PreferenceKeys.BiometricUnlockEnabled),
            "true",
            StringComparison.OrdinalIgnoreCase);
        if (!enabled)
        {
            return false;
        }

        try
        {
            return await _biometrics.IsAvailableAsync();
        }
        catch (Exception exception)
        {
            _logger.LogWarning("Falha ao verificar disponibilidade de biometria ({ErrorType}).", exception.GetType().Name);
            return false;
        }
    }

    private void OnSessionChanged(object? sender, SessionChangedEventArgs e)
    {
        var session = e.Session;
        MainThread.BeginInvokeOnMainThread(() => ApplyTabPermissions(session));
    }

    private void ApplyTabPermissions(SessionState? session)
    {
        // I-09: abas de consulta dependem da permissao de leitura (politica interina TAG:1011).
        var canRead = session is not null && session.HasPermission(SessionConstants.ReadPermissionTag);
        DashboardTab.IsVisible = canRead;
        SalesTab.IsVisible = canRead;
        CashTab.IsVisible = canRead;
        FinanceTab.IsVisible = canRead;
        MoreTab.IsVisible = true;
    }
}
