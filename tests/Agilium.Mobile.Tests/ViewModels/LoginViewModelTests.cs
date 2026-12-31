using Agilium.Mobile.Core.Models;
using Agilium.Mobile.Core.Services;
using Agilium.Mobile.Core.ViewModels;
using Agilium.Mobile.Tests.TestDoubles;
using Microsoft.Extensions.Logging.Abstractions;

namespace Agilium.Mobile.Tests.ViewModels;

public sealed class LoginViewModelTests
{
    private static readonly CompanyOption CompanyA = new() { CompanyId = "123", DisplayName = "Auto Posto A" };
    private static readonly CompanyOption CompanyB = new() { CompanyId = "456", DisplayName = "Posto B" };

    [Fact]
    public async Task PrepareAsync_LoadsCompaniesAndPreselectsLastCompany()
    {
        var fixture = CreateFixture();
        fixture.Auth.CompaniesResult = CompanyListResult.Success([CompanyA, CompanyB]);
        fixture.Preferences.SaveLastCompany(CompanyB);

        await fixture.ViewModel.PrepareAsync();

        Assert.Equal([CompanyA, CompanyB], fixture.ViewModel.Companies);
        Assert.Equal(CompanyB, fixture.ViewModel.SelectedCompany);
        Assert.True(fixture.ViewModel.HasSelectedCompany);
        Assert.False(fixture.ViewModel.ShowCompanyList);
        Assert.Equal(1, fixture.Auth.GetCompaniesCalls);
    }

    [Fact]
    public async Task CompanySearch_FiltersByNameAndCompanyId()
    {
        var fixture = CreateFixture();
        fixture.Auth.CompaniesResult = CompanyListResult.Success([CompanyA, CompanyB]);
        await fixture.ViewModel.PrepareAsync();

        fixture.ViewModel.CompanySearch = "posto b";
        Assert.Equal([CompanyB], fixture.ViewModel.Companies);

        fixture.ViewModel.CompanySearch = "456";
        Assert.Equal([CompanyB], fixture.ViewModel.Companies);

        fixture.ViewModel.CompanySearch = "inexistente";
        Assert.Empty(fixture.ViewModel.Companies);
        Assert.True(fixture.ViewModel.IsCompanyListEmpty);

        fixture.ViewModel.CompanySearch = string.Empty;
        Assert.Equal(2, fixture.ViewModel.Companies.Count);
    }

    [Fact]
    public async Task LoadCompaniesAsync_ShowsErrorAndRetryRecovers()
    {
        var fixture = CreateFixture();
        fixture.Auth.CompaniesResult = CompanyListResult.Failure(new AppError("COMPANY_LIST_UNAVAILABLE", "Serviço indisponível", "Banco legado indisponível."));

        await fixture.ViewModel.PrepareAsync();

        Assert.True(fixture.ViewModel.HasCompaniesError);
        Assert.Equal("Banco legado indisponível.", fixture.ViewModel.CompaniesError);
        Assert.Empty(fixture.ViewModel.Companies);

        fixture.Auth.CompaniesResult = CompanyListResult.Success([CompanyA]);
        await fixture.ViewModel.LoadCompaniesCommand.ExecuteAsync(null);

        Assert.False(fixture.ViewModel.HasCompaniesError);
        Assert.Equal([CompanyA], fixture.ViewModel.Companies);
        Assert.Equal(2, fixture.Auth.GetCompaniesCalls);
    }

    [Fact]
    public async Task SignInAsync_ValidatesRequiredFields()
    {
        var fixture = CreateFixture();
        fixture.Auth.CompaniesResult = CompanyListResult.Success([CompanyA]);
        await fixture.ViewModel.PrepareAsync();

        await fixture.ViewModel.SignInCommand.ExecuteAsync(null);
        Assert.Equal("Selecione a empresa.", fixture.ViewModel.ErrorMessage);

        fixture.ViewModel.SelectCompanyCommand.Execute(CompanyA);
        await fixture.ViewModel.SignInCommand.ExecuteAsync(null);
        Assert.Equal("Informe o usuário.", fixture.ViewModel.ErrorMessage);

        fixture.ViewModel.UserName = "maria";
        await fixture.ViewModel.SignInCommand.ExecuteAsync(null);
        Assert.Equal("Informe a senha.", fixture.ViewModel.ErrorMessage);
        Assert.Equal(0, fixture.Auth.LoginCalls);
    }

    [Fact]
    public async Task SignInAsync_SuccessStartsSessionAndNavigatesToMain()
    {
        var fixture = CreateFixture();
        fixture.Auth.CompaniesResult = CompanyListResult.Success([CompanyA]);
        var token = JwtTestHelper.CreateToken(fixture.Clock.UtcNow.AddMinutes(15), ["TAG:1011"]);
        fixture.Auth.LoginResult = LoginOutcome.Success(CreateUser(), token);
        await fixture.ViewModel.PrepareAsync();
        fixture.ViewModel.SelectCompanyCommand.Execute(CompanyA);
        fixture.ViewModel.UserName = "maria";
        fixture.ViewModel.Password = "segredo";

        await fixture.ViewModel.SignInCommand.ExecuteAsync(null);

        Assert.Null(fixture.ViewModel.ErrorMessage);
        Assert.Equal(string.Empty, fixture.ViewModel.Password);
        Assert.Equal(new LoginCredentials("maria", "segredo", "123"), fixture.Auth.LastCredentials);
        Assert.True(fixture.Session.IsAuthenticated);
        Assert.Equal(token, fixture.Store.Tokens[ApiApplications.Manager]);
        Assert.Equal("123", fixture.Preferences.LastCompanyId);
        Assert.Single(fixture.Navigation.GoToMainCalls);
        Assert.Empty(fixture.Navigation.GoToLoginCalls);
    }

    [Fact]
    public async Task SignInAsync_FailureShowsApiMessageWithoutNavigation()
    {
        var fixture = CreateFixture();
        fixture.Auth.CompaniesResult = CompanyListResult.Success([CompanyA]);
        fixture.Auth.LoginResult = LoginOutcome.Failure(new AppError("INVALID_CREDENTIALS", "Não foi possível entrar", "Usuário, senha ou empresa inválidos."));
        await fixture.ViewModel.PrepareAsync();
        fixture.ViewModel.SelectCompanyCommand.Execute(CompanyA);
        fixture.ViewModel.UserName = "maria";
        fixture.ViewModel.Password = "errada";

        await fixture.ViewModel.SignInCommand.ExecuteAsync(null);

        Assert.Equal("Usuário, senha ou empresa inválidos.", fixture.ViewModel.ErrorMessage);
        Assert.False(fixture.Session.IsAuthenticated);
        Assert.Empty(fixture.Navigation.GoToMainCalls);
    }

    [Fact]
    public async Task PrepareAsync_ShowsExpiredSessionNoticeAndAcknowledges()
    {
        var fixture = CreateFixture();
        fixture.Auth.CompaniesResult = CompanyListResult.Success([CompanyA]);
        var token = JwtTestHelper.CreateToken(fixture.Clock.UtcNow.AddMinutes(15), ["TAG:1011"]);
        await fixture.Session.StartSessionAsync(LoginOutcome.Success(CreateUser(), token), CompanyA);
        await fixture.Session.EndSessionAsync(SessionEndReason.Expired);

        await fixture.ViewModel.PrepareAsync();

        Assert.True(fixture.ViewModel.HasNoticeMessage);
        Assert.Contains("sessão expirou", fixture.ViewModel.NoticeMessage);
        Assert.Null(fixture.Session.LastEndReason);
    }

    [Fact]
    public async Task PrepareAsync_WhenSwitchingCompany_ShowsCompanyList()
    {
        var fixture = CreateFixture();
        fixture.Auth.CompaniesResult = CompanyListResult.Success([CompanyA, CompanyB]);
        fixture.Preferences.SaveLastCompany(CompanyA);
        var token = JwtTestHelper.CreateToken(fixture.Clock.UtcNow.AddMinutes(15), ["TAG:1011"]);
        await fixture.Session.StartSessionAsync(LoginOutcome.Success(CreateUser(), token), CompanyA);
        await fixture.Session.EndSessionAsync(SessionEndReason.SwitchCompany);

        await fixture.ViewModel.PrepareAsync();

        Assert.True(fixture.ViewModel.ShowCompanyList);
        Assert.Contains("Selecione a empresa", fixture.ViewModel.NoticeMessage);
    }

    private static AuthenticatedUser CreateUser() => new()
    {
        Id = 1,
        UserName = "maria",
        DisplayName = "Maria",
        CompanyId = 123,
        Roles = ["Gestor"],
        Permissions = ["TAG:1011"]
    };

    private static Fixture CreateFixture()
    {
        var clock = new FakeClock();
        var store = new FakeSecureTokenStore();
        var preferencesStore = new FakeLocalPreferences();
        var preferences = new AppPreferences(preferencesStore);
        var auth = new FakeAuthService();
        var session = new SessionService(store, clock, NullLogger<SessionService>.Instance);
        var navigation = new FakeNavigationService();
        var viewModel = new LoginViewModel(auth, session, preferences, navigation, NullLogger<LoginViewModel>.Instance);
        return new Fixture(clock, store, preferences, preferencesStore, auth, session, navigation, viewModel);
    }

    private sealed record Fixture(
        FakeClock Clock,
        FakeSecureTokenStore Store,
        AppPreferences Preferences,
        FakeLocalPreferences PreferencesStore,
        FakeAuthService Auth,
        SessionService Session,
        FakeNavigationService Navigation,
        LoginViewModel ViewModel);
}
