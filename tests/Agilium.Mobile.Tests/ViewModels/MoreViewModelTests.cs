using Agilium.Mobile.Core.Models;
using Agilium.Mobile.Core.Services;
using Agilium.Mobile.Core.ViewModels;
using Agilium.Mobile.Tests.TestDoubles;
using Microsoft.Extensions.Logging.Abstractions;

namespace Agilium.Mobile.Tests.ViewModels;

public sealed class MoreViewModelTests
{
    private const string ManagerBaseUrl = "http://localhost:5179/api/v1/";

    [Fact]
    public async Task OnAppearingAsync_ReflectsBiometricAvailabilityAndPreference()
    {
        var fixture = CreateFixture();
        fixture.Biometrics.Available = true;
        fixture.LocalPreferences.SetString(PreferenceKeys.BiometricUnlockEnabled, "true");

        await fixture.ViewModel.OnAppearingAsync();

        Assert.True(fixture.ViewModel.IsBiometricAvailable);
        Assert.True(fixture.ViewModel.IsBiometricEnabled);

        fixture.ViewModel.IsBiometricEnabled = false;
        Assert.Null(fixture.LocalPreferences.GetString(PreferenceKeys.BiometricUnlockEnabled));

        fixture.ViewModel.IsBiometricEnabled = true;
        Assert.Equal("true", fixture.LocalPreferences.GetString(PreferenceKeys.BiometricUnlockEnabled));
    }

    [Fact]
    public void SaveServer_NormalizesAndPersistsAddress()
    {
        var fixture = CreateFixture();
        fixture.ViewModel.ManagerBaseUrl = "http://10.0.0.50:5179";

        fixture.ViewModel.SaveServerCommand.Execute(null);

        Assert.Equal("http://10.0.0.50:5179/api/v1/", fixture.LocalPreferences.GetString(PreferenceKeys.ManagerBaseUrl));
        Assert.False(fixture.ViewModel.IsServerError);
        Assert.Contains("Endereço salvo", fixture.ViewModel.ServerMessage);
    }

    [Fact]
    public void SaveServer_RejectsInvalidAddress()
    {
        var fixture = CreateFixture();
        fixture.ViewModel.ManagerBaseUrl = "servidor-sem-protocolo";

        fixture.ViewModel.SaveServerCommand.Execute(null);

        Assert.True(fixture.ViewModel.IsServerError);
        Assert.NotNull(fixture.ViewModel.ServerMessage);
        Assert.Null(fixture.LocalPreferences.GetString(PreferenceKeys.ManagerBaseUrl));
    }

    [Fact]
    public async Task SignOut_ConfirmsBeforeEndingSession()
    {
        var fixture = CreateFixture();
        await StartSessionAsync(fixture);
        fixture.Dialogs.ConfirmResult = false;

        await fixture.ViewModel.SignOutCommand.ExecuteAsync(null);
        Assert.True(fixture.Session.IsAuthenticated);

        fixture.Dialogs.ConfirmResult = true;
        await fixture.ViewModel.SignOutCommand.ExecuteAsync(null);

        Assert.False(fixture.Session.IsAuthenticated);
        Assert.Equal(SessionEndReason.UserRequested, fixture.Session.LastEndReason);
        Assert.Single(fixture.Navigation.GoToLoginCalls);
    }

    private static async Task StartSessionAsync(Fixture fixture)
    {
        var token = JwtTestHelper.CreateToken(fixture.Clock.UtcNow.AddMinutes(15), ["TAG:1011"]);
        var user = new AuthenticatedUser { Id = 1, UserName = "maria", DisplayName = "Maria", CompanyId = 123 };
        await fixture.Session.StartSessionAsync(
            LoginOutcome.Success(user, token),
            new CompanyOption { CompanyId = "123", DisplayName = "Empresa X" });
    }

    private static Fixture CreateFixture()
    {
        var clock = new FakeClock();
        var store = new FakeSecureTokenStore();
        var localPreferences = new FakeLocalPreferences();
        var appPreferences = new AppPreferences(localPreferences);
        var endpoints = new ApiEndpointProvider(
            localPreferences,
            new ApiEndpointOptions { DefaultManagerBaseUrl = ManagerBaseUrl, DefaultPdvBaseUrl = "http://localhost:5154/api/v1/" });
        var session = new SessionService(store, clock, NullLogger<SessionService>.Instance);
        var navigation = new FakeNavigationService();
        var dialogs = new FakeDialogService();
        var biometrics = new FakeBiometricService();
        var viewModel = new MoreViewModel(
            session,
            navigation,
            dialogs,
            endpoints,
            appPreferences,
            new FakeAppEnvironment(),
            biometrics,
            localPreferences,
            NullLogger<MoreViewModel>.Instance);
        return new Fixture(clock, store, localPreferences, session, navigation, dialogs, biometrics, viewModel);
    }

    private sealed record Fixture(
        FakeClock Clock,
        FakeSecureTokenStore Store,
        FakeLocalPreferences LocalPreferences,
        SessionService Session,
        FakeNavigationService Navigation,
        FakeDialogService Dialogs,
        FakeBiometricService Biometrics,
        MoreViewModel ViewModel);
}
