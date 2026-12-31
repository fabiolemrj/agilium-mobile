using Agilium.Mobile.Core.Services;

namespace Agilium.Mobile.Services;

public sealed class ShellNavigationService : INavigationService
{
    public string? PendingReturnRoute { get; private set; }

    public Task GoToLoginAsync(string? returnRoute = null, CancellationToken cancellationToken = default)
    {
        PendingReturnRoute = AppRoutes.IsMainRoute(returnRoute) ? returnRoute : null;
        return MainThread.InvokeOnMainThreadAsync(() => Shell.Current.GoToAsync(AppRoutes.Login, animate: false));
    }

    public Task GoToMainAsync(string? route = null, CancellationToken cancellationToken = default)
    {
        var target = AppRoutes.IsMainRoute(route) ? route! : PendingReturnRoute ?? AppRoutes.Dashboard;
        PendingReturnRoute = null;
        return MainThread.InvokeOnMainThreadAsync(() => Shell.Current.GoToAsync(target, animate: false));
    }
}
