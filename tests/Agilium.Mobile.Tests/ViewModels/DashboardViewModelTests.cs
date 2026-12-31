using Agilium.Mobile.Core.Models;
using Agilium.Mobile.Core.Services;
using Agilium.Mobile.Core.ViewModels;
using Agilium.Mobile.Tests.TestDoubles;
using Microsoft.Extensions.Logging.Abstractions;

namespace Agilium.Mobile.Tests.ViewModels;

public sealed class DashboardViewModelTests
{
    private static readonly CompanyOption Company = new() { CompanyId = "123", DisplayName = "Empresa X" };

    [Fact]
    public async Task ShowsSessionSummaryAndExpiration()
    {
        var fixture = await CreateFixtureAsync(clock => clock.UtcNow.AddMinutes(15), ["TAG:1011"]);

        Assert.Equal("Empresa X", fixture.ViewModel.CompanyName);
        Assert.Equal("Maria", fixture.ViewModel.UserDisplayName);
        Assert.Contains("15 min", fixture.ViewModel.SessionExpirationText);
        Assert.False(fixture.ViewModel.IsExpiringSoon);
        Assert.True(fixture.ViewModel.HasReadAccess);
        Assert.False(fixture.ViewModel.IsReadAccessBlocked);
    }

    [Fact]
    public async Task ShowsWarningBannerWhenSessionIsAboutToExpire()
    {
        var fixture = await CreateFixtureAsync(clock => clock.UtcNow.AddMinutes(15), ["TAG:1011"]);
        fixture.Clock.Advance(TimeSpan.FromMinutes(12));

        await fixture.ViewModel.OnAppearingAsync();

        Assert.True(fixture.ViewModel.IsExpiringSoon);
        Assert.Contains("3 min", fixture.ViewModel.ExpirationBannerText);
    }

    [Fact]
    public async Task ShowsReadAccessNoticeWhenTagIsMissing()
    {
        var fixture = await CreateFixtureAsync(clock => clock.UtcNow.AddMinutes(15), ["TAG:2000"]);

        Assert.False(fixture.ViewModel.HasReadAccess);
        Assert.True(fixture.ViewModel.IsReadAccessBlocked);
        Assert.Contains("TAG:1011", fixture.ViewModel.ReadAccessNotice);
    }

    [Fact]
    public async Task SignOut_RequiresConfirmationAndEndsSession()
    {
        var fixture = await CreateFixtureAsync(clock => clock.UtcNow.AddMinutes(15), ["TAG:1011"]);
        fixture.Dialogs.ConfirmResult = false;

        await fixture.ViewModel.SignOutCommand.ExecuteAsync(null);
        Assert.True(fixture.Session.IsAuthenticated);
        Assert.Empty(fixture.Navigation.GoToLoginCalls);

        fixture.Dialogs.ConfirmResult = true;
        await fixture.ViewModel.SignOutCommand.ExecuteAsync(null);

        Assert.False(fixture.Session.IsAuthenticated);
        Assert.Equal(SessionEndReason.UserRequested, fixture.Session.LastEndReason);
        Assert.Single(fixture.Navigation.GoToLoginCalls);
        Assert.Empty(fixture.Store.Tokens);
    }

    [Fact]
    public async Task SwitchCompany_EndsSessionWithSwitchReason()
    {
        var fixture = await CreateFixtureAsync(clock => clock.UtcNow.AddMinutes(15), ["TAG:1011"]);

        await fixture.ViewModel.SwitchCompanyCommand.ExecuteAsync(null);

        Assert.False(fixture.Session.IsAuthenticated);
        Assert.Equal(SessionEndReason.SwitchCompany, fixture.Session.LastEndReason);
        Assert.Single(fixture.Navigation.GoToLoginCalls);
    }

    private static async Task<Fixture> CreateFixtureAsync(Func<FakeClock, DateTimeOffset> expiresAt, string[] permissions)
    {
        var clock = new FakeClock();
        var store = new FakeSecureTokenStore();
        var session = new SessionService(store, clock, NullLogger<SessionService>.Instance);
        var token = JwtTestHelper.CreateToken(expiresAt(clock), permissions);
        var user = new AuthenticatedUser
        {
            Id = 1,
            UserName = "maria",
            DisplayName = "Maria",
            CompanyId = 123,
            Permissions = permissions
        };
        await session.StartSessionAsync(LoginOutcome.Success(user, token), Company);

        var navigation = new FakeNavigationService();
        var dialogs = new FakeDialogService();
        var viewModel = new DashboardViewModel(session, navigation, dialogs, NullLogger<DashboardViewModel>.Instance);
        return new Fixture(clock, store, session, navigation, dialogs, viewModel);
    }

    private sealed record Fixture(
        FakeClock Clock,
        FakeSecureTokenStore Store,
        SessionService Session,
        FakeNavigationService Navigation,
        FakeDialogService Dialogs,
        DashboardViewModel ViewModel);
}
