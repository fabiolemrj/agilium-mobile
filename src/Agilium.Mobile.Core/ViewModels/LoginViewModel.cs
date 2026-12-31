using System.Collections.ObjectModel;
using Agilium.Mobile.Core.Models;
using Agilium.Mobile.Core.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;

namespace Agilium.Mobile.Core.ViewModels;

public partial class LoginViewModel : ObservableObject
{
    private readonly IAuthService _authService;
    private readonly ISessionService _sessionService;
    private readonly AppPreferences _preferences;
    private readonly INavigationService _navigation;
    private readonly ILogger<LoginViewModel> _logger;

    private IReadOnlyList<CompanyOption> _allCompanies = [];
    private bool _companiesLoaded;
    private bool _keepCompanyListVisible;

    public LoginViewModel(
        IAuthService authService,
        ISessionService sessionService,
        AppPreferences preferences,
        INavigationService navigation,
        ILogger<LoginViewModel> logger)
    {
        _authService = authService;
        _sessionService = sessionService;
        _preferences = preferences;
        _navigation = navigation;
        _logger = logger;
    }

    public ObservableCollection<CompanyOption> Companies { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectedCompany))]
    [NotifyPropertyChangedFor(nameof(ShowCompanyList))]
    private CompanyOption? _selectedCompany;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowCompanyList))]
    private bool _isSelectingCompany = true;

    [ObservableProperty]
    private string _companySearch = string.Empty;

    [ObservableProperty]
    private bool _isLoadingCompanies;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasCompaniesError))]
    private string? _companiesError;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasErrorMessage))]
    private string? _errorMessage;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoticeMessage))]
    private string? _noticeMessage;

    [ObservableProperty]
    private string _userName = string.Empty;

    [ObservableProperty]
    private string _password = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SignInCommand))]
    [NotifyPropertyChangedFor(nameof(IsNotSigningIn))]
    private bool _isSigningIn;

    public bool HasSelectedCompany => SelectedCompany is not null;

    public bool ShowCompanyList => IsSelectingCompany || SelectedCompany is null;

    public bool HasCompaniesError => !string.IsNullOrWhiteSpace(CompaniesError);

    public bool HasErrorMessage => !string.IsNullOrWhiteSpace(ErrorMessage);

    public bool HasNoticeMessage => !string.IsNullOrWhiteSpace(NoticeMessage);

    public bool IsNotSigningIn => !IsSigningIn;

    public bool IsCompanyListEmpty =>
        !IsLoadingCompanies && !HasCompaniesError && _companiesLoaded && Companies.Count == 0;

    public async Task PrepareAsync()
    {
        ApplyEndReasonNotice();
        if (!_companiesLoaded && !IsLoadingCompanies)
        {
            await LoadCompaniesAsync();
        }
    }

    private void ApplyEndReasonNotice()
    {
        var reason = _sessionService.LastEndReason;
        if (reason is null || reason == SessionEndReason.None)
        {
            return;
        }

        NoticeMessage = reason switch
        {
            SessionEndReason.Expired => "Sua sessão expirou. Entre novamente para continuar.",
            SessionEndReason.Unauthorized => "Sua sessão não é mais válida. Entre novamente para continuar.",
            SessionEndReason.SwitchCompany => "Selecione a empresa desejada e entre novamente.",
            _ => NoticeMessage
        };

        if (reason == SessionEndReason.SwitchCompany)
        {
            IsSelectingCompany = true;
            _keepCompanyListVisible = true;
        }

        _sessionService.AcknowledgeEndReason();
    }

    [RelayCommand]
    private async Task LoadCompaniesAsync()
    {
        if (IsLoadingCompanies)
        {
            return;
        }

        IsLoadingCompanies = true;
        CompaniesError = null;
        OnPropertyChanged(nameof(IsCompanyListEmpty));

        try
        {
            var result = await _authService.GetCompaniesAsync();
            if (!result.Succeeded)
            {
                _companiesLoaded = false;
                _allCompanies = [];
                Companies.Clear();
                CompaniesError = result.Error?.Message ?? "Não foi possível carregar as empresas.";
                return;
            }

            _allCompanies = result.Companies;
            _companiesLoaded = true;
            PreselectLastCompany();
            ApplyCompanyFilter();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Falha inesperada ao carregar empresas.");
            CompaniesError = "Não foi possível carregar as empresas. Tente novamente.";
        }
        finally
        {
            IsLoadingCompanies = false;
            OnPropertyChanged(nameof(IsCompanyListEmpty));
        }
    }

    [RelayCommand]
    private void SelectCompany(CompanyOption? company)
    {
        if (company is null)
        {
            return;
        }

        SelectedCompany = company;
        IsSelectingCompany = false;
        ErrorMessage = null;
    }

    [RelayCommand]
    private void ChangeCompany()
    {
        IsSelectingCompany = true;
        CompanySearch = string.Empty;
        ApplyCompanyFilter();
    }

    [RelayCommand(CanExecute = nameof(CanSignIn))]
    private async Task SignInAsync()
    {
        ErrorMessage = null;

        if (SelectedCompany is null)
        {
            ErrorMessage = "Selecione a empresa.";
            return;
        }

        if (string.IsNullOrWhiteSpace(UserName))
        {
            ErrorMessage = "Informe o usuário.";
            return;
        }

        if (string.IsNullOrEmpty(Password))
        {
            ErrorMessage = "Informe a senha.";
            return;
        }

        IsSigningIn = true;
        try
        {
            var outcome = await _authService.LoginAsync(new LoginCredentials(UserName, Password, SelectedCompany.CompanyId));
            if (!outcome.Succeeded)
            {
                ErrorMessage = outcome.Error?.Message ?? "Não foi possível entrar.";
                return;
            }

            await _sessionService.StartSessionAsync(outcome, SelectedCompany);
            _preferences.SaveLastCompany(SelectedCompany);
            Password = string.Empty;
            NoticeMessage = null;
            await _navigation.GoToMainAsync();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Falha inesperada no login.");
            ErrorMessage = "Ocorreu um erro inesperado. Tente novamente.";
        }
        finally
        {
            IsSigningIn = false;
        }
    }

    private bool CanSignIn() => !IsSigningIn;

    partial void OnCompanySearchChanged(string value) => ApplyCompanyFilter();

    private void PreselectLastCompany()
    {
        var lastId = _preferences.LastCompanyId;
        var last = string.IsNullOrWhiteSpace(lastId)
            ? null
            : _allCompanies.FirstOrDefault(company => string.Equals(company.CompanyId, lastId, StringComparison.Ordinal));

        if (last is not null)
        {
            SelectedCompany = last;
            IsSelectingCompany = _keepCompanyListVisible;
            _keepCompanyListVisible = false;
            return;
        }

        if (SelectedCompany is not null && !_allCompanies.Contains(SelectedCompany))
        {
            SelectedCompany = null;
            IsSelectingCompany = true;
        }
    }

    private void ApplyCompanyFilter()
    {
        var term = CompanySearch?.Trim() ?? string.Empty;
        IReadOnlyList<CompanyOption> matches = term.Length == 0
            ? _allCompanies
            : _allCompanies
                .Where(company =>
                    company.DisplayName.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || company.CompanyId.Contains(term, StringComparison.OrdinalIgnoreCase))
                .ToList();

        Companies.Clear();
        foreach (var company in matches)
        {
            Companies.Add(company);
        }

        OnPropertyChanged(nameof(IsCompanyListEmpty));
    }
}
