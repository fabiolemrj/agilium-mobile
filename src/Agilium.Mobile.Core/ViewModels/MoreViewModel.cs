using Agilium.Mobile.Core.Models;
using Agilium.Mobile.Core.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;

namespace Agilium.Mobile.Core.ViewModels;

public partial class MoreViewModel : ObservableObject
{
    private readonly ISessionService _sessionService;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly IApiEndpointProvider _endpoints;
    private readonly AppPreferences _preferences;
    private readonly IAppEnvironment _environment;
    private readonly IBiometricService _biometrics;
    private readonly ILocalPreferences _localPreferences;
    private readonly ILogger<MoreViewModel> _logger;
    private bool _isLoadingBiometricPreference;

    [ObservableProperty]
    private string _companyName = "—";

    [ObservableProperty]
    private string _userDisplayName = string.Empty;

    [ObservableProperty]
    private string _userName = string.Empty;

    [ObservableProperty]
    private string _appVersion = string.Empty;

    [ObservableProperty]
    private string _managerBaseUrl = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasServerMessage))]
    private string? _serverMessage;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsServerError))]
    private bool _serverMessageIsError;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BiometricHint))]
    private bool _isBiometricAvailable;

    [ObservableProperty]
    private bool _isBiometricEnabled;

    public MoreViewModel(
        ISessionService sessionService,
        INavigationService navigation,
        IDialogService dialogs,
        IApiEndpointProvider endpoints,
        AppPreferences preferences,
        IAppEnvironment environment,
        IBiometricService biometrics,
        ILocalPreferences localPreferences,
        ILogger<MoreViewModel> logger)
    {
        _sessionService = sessionService;
        _navigation = navigation;
        _dialogs = dialogs;
        _endpoints = endpoints;
        _preferences = preferences;
        _environment = environment;
        _biometrics = biometrics;
        _localPreferences = localPreferences;
        _logger = logger;

        _sessionService.Changed += (_, _) => Refresh();
        Refresh();
    }

    public bool HasServerMessage => !string.IsNullOrWhiteSpace(ServerMessage);

    public bool IsServerError => ServerMessageIsError;

    public string BiometricHint => IsBiometricAvailable
        ? "Pede sua digital/Face ID ao abrir o app com uma sessão salva."
        : "Biometria indisponível neste aparelho (ou sem bloqueio de tela configurado).";

    public async Task OnAppearingAsync()
    {
        Refresh();
        var available = false;
        try
        {
            available = await _biometrics.IsAvailableAsync();
        }
        catch (Exception exception)
        {
            _logger.LogWarning("Falha ao verificar biometria ({ErrorType}).", exception.GetType().Name);
        }

        IsBiometricAvailable = available;

        _isLoadingBiometricPreference = true;
        IsBiometricEnabled = string.Equals(
            _localPreferences.GetString(PreferenceKeys.BiometricUnlockEnabled),
            "true",
            StringComparison.OrdinalIgnoreCase);
        _isLoadingBiometricPreference = false;
    }

    partial void OnIsBiometricEnabledChanged(bool value)
    {
        if (_isLoadingBiometricPreference)
        {
            return;
        }

        if (value)
        {
            _localPreferences.SetString(PreferenceKeys.BiometricUnlockEnabled, "true");
        }
        else
        {
            _localPreferences.Remove(PreferenceKeys.BiometricUnlockEnabled);
        }
    }

    [RelayCommand]
    private void SaveServer()
    {
        if (!ApiEndpointUrl.TryNormalize(ManagerBaseUrl, out var normalized, out var error))
        {
            ServerMessageIsError = true;
            ServerMessage = error;
            return;
        }

        _preferences.SaveManagerBaseUrl(normalized);
        ManagerBaseUrl = normalized;
        ServerMessageIsError = false;
        ServerMessage = "Endereço salvo. Ele será usado na próxima tentativa de login.";
    }

    [RelayCommand]
    private async Task SwitchCompanyAsync()
    {
        var confirmed = await _dialogs.ConfirmAsync(
            "Trocar empresa",
            "Para trocar de empresa é necessário entrar novamente. Continuar?",
            "Trocar empresa",
            "Cancelar");
        if (!confirmed)
        {
            return;
        }

        await _sessionService.EndSessionAsync(SessionEndReason.SwitchCompany);
        await _navigation.GoToLoginAsync();
    }

    [RelayCommand]
    private async Task SignOutAsync()
    {
        var confirmed = await _dialogs.ConfirmAsync(
            "Sair",
            "Deseja sair e encerrar a sessão neste aparelho?",
            "Sair",
            "Cancelar");
        if (!confirmed)
        {
            return;
        }

        await _sessionService.EndSessionAsync(SessionEndReason.UserRequested);
        await _navigation.GoToLoginAsync();
    }

    private void Refresh()
    {
        var session = _sessionService.Current;
        CompanyName = session?.Company.DisplayName ?? "—";
        UserDisplayName = session is null
            ? string.Empty
            : string.IsNullOrWhiteSpace(session.User.DisplayName) ? session.User.UserName : session.User.DisplayName;
        UserName = session?.User.UserName ?? string.Empty;
        AppVersion = _environment.AppVersion;

        try
        {
            ManagerBaseUrl = _endpoints.ManagerBaseUri.ToString();
        }
        catch (InvalidOperationException exception)
        {
            _logger.LogWarning("Endereço da API indisponível: {ErrorType}.", exception.GetType().Name);
            ManagerBaseUrl = string.Empty;
        }
    }
}
