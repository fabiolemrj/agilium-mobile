namespace Agilium.Mobile.Core.Services;

public static class AppRoutes
{
    public const string Loading = "//loading";
    public const string Login = "//login";
    public const string Main = "//main";
    public const string Dashboard = "//main/painel";
    public const string Sales = "//main/vendas";
    public const string Cash = "//main/caixa";
    public const string Finance = "//main/financeiro";
    public const string More = "//main/mais";

    public static bool IsMainRoute(string? route) =>
        !string.IsNullOrWhiteSpace(route) && route.StartsWith("//main/", StringComparison.Ordinal);
}

public interface INavigationService
{
    string? PendingReturnRoute { get; }

    Task GoToLoginAsync(string? returnRoute = null, CancellationToken cancellationToken = default);

    Task GoToMainAsync(string? route = null, CancellationToken cancellationToken = default);
}

public interface IDialogService
{
    Task<bool> ConfirmAsync(string title, string message, string acceptText, string cancelText);

    Task AlertAsync(string title, string message, string okText = "OK");
}

public interface IAppEnvironment
{
    string AppVersion { get; }
}

public enum BiometricAuthResult
{
    Succeeded,
    Cancelled,
    Failed,
    Unavailable
}

public interface IBiometricService
{
    Task<bool> IsAvailableAsync();

    Task<BiometricAuthResult> AuthenticateAsync(string title, string reason, CancellationToken cancellationToken = default);
}
