using Agilium.Mobile.Core.Services;

namespace Agilium.Mobile.Tests.TestDoubles;

public sealed class FakeNavigationService : INavigationService
{
    public string? PendingReturnRoute { get; private set; }

    public List<string?> GoToLoginCalls { get; } = [];

    public List<string?> GoToMainCalls { get; } = [];

    public Task GoToLoginAsync(string? returnRoute = null, CancellationToken cancellationToken = default)
    {
        GoToLoginCalls.Add(returnRoute);
        PendingReturnRoute = returnRoute;
        return Task.CompletedTask;
    }

    public Task GoToMainAsync(string? route = null, CancellationToken cancellationToken = default)
    {
        GoToMainCalls.Add(route);
        PendingReturnRoute = null;
        return Task.CompletedTask;
    }
}

public sealed class FakeDialogService : IDialogService
{
    public bool ConfirmResult { get; set; } = true;

    public List<string> ConfirmTitles { get; } = [];

    public Task<bool> ConfirmAsync(string title, string message, string acceptText, string cancelText)
    {
        ConfirmTitles.Add(title);
        return Task.FromResult(ConfirmResult);
    }

    public Task AlertAsync(string title, string message, string okText = "OK") => Task.CompletedTask;
}

public sealed class FakeAppEnvironment : IAppEnvironment
{
    public string AppVersion { get; set; } = "0.1.0-test";
}

public sealed class FakeBiometricService : IBiometricService
{
    public bool Available { get; set; }

    public BiometricAuthResult Result { get; set; } = BiometricAuthResult.Succeeded;

    public Task<bool> IsAvailableAsync() => Task.FromResult(Available);

    public Task<BiometricAuthResult> AuthenticateAsync(string title, string reason, CancellationToken cancellationToken = default) =>
        Task.FromResult(Result);
}
