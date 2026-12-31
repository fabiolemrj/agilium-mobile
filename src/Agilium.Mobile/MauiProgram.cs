using Agilium.Mobile.Core.Services;
using Agilium.Mobile.Core.ViewModels;
using Agilium.Mobile.Services;
using Agilium.Mobile.Views;
using Microsoft.Extensions.Logging;

namespace Agilium.Mobile;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

#if DEBUG
        builder.Logging.AddDebug();
#endif

        builder.Services.AddSingleton<IClock, SystemClock>();
        builder.Services.AddSingleton<ISecureTokenStore, SecureStorageTokenStore>();
        builder.Services.AddSingleton<ILocalPreferences, MauiLocalPreferences>();
        builder.Services.AddSingleton<AppPreferences>();
        builder.Services.AddSingleton(ApiEndpointDefaults.ToOptions());
        builder.Services.AddSingleton<IApiEndpointProvider, ApiEndpointProvider>();
        builder.Services.AddSingleton<ISessionService, SessionService>();
        builder.Services.AddSingleton<IAuthService>(provider => new AuthService(
            new HttpClient { Timeout = TimeSpan.FromSeconds(30) },
            provider.GetRequiredService<IApiEndpointProvider>(),
            provider.GetRequiredService<ILogger<AuthService>>()));
        builder.Services.AddSingleton<INavigationService, ShellNavigationService>();
        builder.Services.AddSingleton<IDialogService, ShellDialogService>();
        builder.Services.AddSingleton<IAppEnvironment, MauiAppEnvironment>();
        builder.Services.AddSingleton<IBiometricService, AndroidBiometricService>();

        builder.Services.AddSingleton<AppShell>();
        builder.Services.AddTransient<LoginViewModel>();
        builder.Services.AddTransient<LoginPage>();
        builder.Services.AddTransient<StartupPage>();
        builder.Services.AddSingleton<DashboardViewModel>();
        builder.Services.AddSingleton<DashboardPage>();
        builder.Services.AddSingleton<MoreViewModel>();
        builder.Services.AddSingleton<MorePage>();
        builder.Services.AddSingleton<SalesModulePage>();
        builder.Services.AddSingleton<CashModulePage>();
        builder.Services.AddSingleton<FinanceModulePage>();

        return builder.Build();
    }
}
