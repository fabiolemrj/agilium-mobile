using Agilium.Mobile.Core.Services;

namespace Agilium.Mobile.Services;

public sealed class ShellDialogService : IDialogService
{
    public Task<bool> ConfirmAsync(string title, string message, string acceptText, string cancelText) =>
        MainThread.InvokeOnMainThreadAsync(() => Shell.Current.DisplayAlert(title, message, acceptText, cancelText));

    public Task AlertAsync(string title, string message, string okText = "OK") =>
        MainThread.InvokeOnMainThreadAsync(() => Shell.Current.DisplayAlert(title, message, okText));
}
