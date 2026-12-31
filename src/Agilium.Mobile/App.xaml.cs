using Agilium.Mobile.Core.Services;
using Microsoft.Extensions.Logging;

namespace Agilium.Mobile;

public partial class App : Application
{
    private readonly ISessionService _sessionService;
    private readonly INavigationService _navigation;
    private readonly AppShell _appShell;
    private readonly ILogger<App> _logger;
    private IDispatcherTimer? _expiryTimer;

    public App(
        AppShell appShell,
        ISessionService sessionService,
        INavigationService navigation,
        ILogger<App> logger)
    {
        InitializeComponent();
        _appShell = appShell;
        _sessionService = sessionService;
        _navigation = navigation;
        _logger = logger;
        _sessionService.Expired += OnSessionExpired;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var window = new Window(_appShell);
        StartExpiryTimer(window.Dispatcher);
        return window;
    }

    private void StartExpiryTimer(IDispatcher dispatcher)
    {
        _expiryTimer = dispatcher.CreateTimer();
        _expiryTimer.Interval = TimeSpan.FromSeconds(10);
        _expiryTimer.IsRepeating = true;
        _expiryTimer.Tick += async (_, _) =>
        {
            try
            {
                await _sessionService.EvaluateExpiryAsync();
            }
            catch (Exception exception)
            {
                _logger.LogWarning("Falha ao avaliar a expiração da sessão ({ErrorType}).", exception.GetType().Name);
            }
        };
        _expiryTimer.Start();
    }

    private void OnSessionExpired(object? sender, SessionExpiredEventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            try
            {
                var currentRoute = Shell.Current?.CurrentState?.Location?.OriginalString;
                // I-05: preserva a rota de origem para voltar apos o re-login.
                await _navigation.GoToLoginAsync(AppRoutes.IsMainRoute(currentRoute) ? currentRoute : null);
            }
            catch (Exception exception)
            {
                _logger.LogWarning("Falha ao redirecionar para o login após expiração ({ErrorType}).", exception.GetType().Name);
            }
        });
    }
}
