using Agilium.Mobile.Core.Models;
using Agilium.Mobile.Core.ViewModels;

namespace Agilium.Mobile.Views;

public partial class LoginPage : ContentPage
{
    private readonly LoginViewModel _viewModel;

    public LoginPage(LoginViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;

#if ANDROID
        UsernameEntry.HandlerChanged += (_, _) => ApplyAutofill(UsernameEntry, forPassword: false);
        PasswordEntry.HandlerChanged += (_, _) => ApplyAutofill(PasswordEntry, forPassword: true);
        ApplyAutofill(UsernameEntry, forPassword: false);
        ApplyAutofill(PasswordEntry, forPassword: true);
#endif
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.PrepareAsync();
    }

    private void OnCompanyTapped(object? sender, TappedEventArgs e)
    {
        if (sender is VisualElement { BindingContext: CompanyOption company })
        {
            _viewModel.SelectCompanyCommand.Execute(company);
        }
    }

    private void OnPasswordCompleted(object? sender, EventArgs e)
    {
        if (_viewModel.SignInCommand.CanExecute(null))
        {
            _viewModel.SignInCommand.Execute(null);
        }
    }

#if ANDROID
    private static void ApplyAutofill(Entry entry, bool forPassword)
    {
        // I-20: deixa o gerenciador de senhas do aparelho preencher usuario e senha.
        if (!OperatingSystem.IsAndroidVersionAtLeast(26))
        {
            return;
        }

        if (entry.Handler?.PlatformView is Android.Views.View view)
        {
            var hint = forPassword
                ? Android.Views.View.AutofillHintPassword
                : Android.Views.View.AutofillHintUsername;
            view.SetAutofillHints(new[] { hint });
            view.ImportantForAutofill = Android.Views.ImportantForAutofill.Yes;
        }
    }
#endif
}
