using Agilium.Mobile.Core.Models;
using Agilium.Mobile.Core.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;

namespace Agilium.Mobile.Core.ViewModels;

/// <summary>
/// Painel da fase M0: mostra a sessao ativa e os caminhos de troca de empresa/saida.
/// Os indicadores (M-02/I-24) entram na fase M1.
/// </summary>
public partial class DashboardViewModel : ObservableObject
{
    private readonly ISessionService _sessionService;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly ILogger<DashboardViewModel> _logger;

    [ObservableProperty]
    private string _companyName = "—";

    [ObservableProperty]
    private string _userDisplayName = string.Empty;

    [ObservableProperty]
    private string _sessionExpirationText = string.Empty;

    [ObservableProperty]
    private bool _isExpiringSoon;

    [ObservableProperty]
    private string _expirationBannerText = string.Empty;

    [ObservableProperty]
    private bool _hasReadAccess = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsReadAccessBlocked))]
    private string _readAccessNotice = string.Empty;

    public DashboardViewModel(
        ISessionService sessionService,
        INavigationService navigation,
        IDialogService dialogs,
        ILogger<DashboardViewModel> logger)
    {
        _sessionService = sessionService;
        _navigation = navigation;
        _dialogs = dialogs;
        _logger = logger;

        _sessionService.Changed += OnSessionChanged;
        _sessionService.ExpirationStateChanged += OnExpirationStateChanged;
        Refresh();
    }

    public bool IsReadAccessBlocked => !string.IsNullOrWhiteSpace(ReadAccessNotice);

    public async Task OnAppearingAsync()
    {
        await _sessionService.EvaluateExpiryAsync();
        Refresh();
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        await _sessionService.EvaluateExpiryAsync();
        Refresh();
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

    private void OnSessionChanged(object? sender, SessionChangedEventArgs e) => Refresh();

    private void OnExpirationStateChanged(object? sender, SessionExpirationStateEventArgs e) =>
        UpdateExpirationText(e.Remaining);

    private void Refresh()
    {
        var session = _sessionService.Current;
        if (session is null)
        {
            CompanyName = "—";
            UserDisplayName = string.Empty;
            SessionExpirationText = string.Empty;
            IsExpiringSoon = false;
            ExpirationBannerText = string.Empty;
            HasReadAccess = false;
            ReadAccessNotice = string.Empty;
            return;
        }

        CompanyName = session.Company.DisplayName;
        UserDisplayName = string.IsNullOrWhiteSpace(session.User.DisplayName) ? session.User.UserName : session.User.DisplayName;
        HasReadAccess = session.HasPermission(SessionConstants.ReadPermissionTag);
        ReadAccessNotice = HasReadAccess
            ? string.Empty
            : "Seu perfil não possui a permissão de leitura (TAG:1011). As consultas ficarão bloqueadas até a liberação no Manager.";
        UpdateExpirationText(_sessionService.RemainingTime);
    }

    private void UpdateExpirationText(TimeSpan? remaining)
    {
        if (remaining is null)
        {
            SessionExpirationText = string.Empty;
            IsExpiringSoon = false;
            ExpirationBannerText = string.Empty;
            return;
        }

        var minutes = Math.Max((int)Math.Ceiling(remaining.Value.TotalMinutes), 0);
        IsExpiringSoon = remaining.Value <= SessionConstants.ExpiryWarningThreshold;
        SessionExpirationText = minutes <= 0
            ? "Sessão expirada"
            : $"Sessão expira em {minutes} min (sem renovação automática).";
        ExpirationBannerText = IsExpiringSoon && minutes > 0
            ? $"Sua sessão expira em {minutes} min. Ao expirar, entre novamente."
            : string.Empty;
    }
}
