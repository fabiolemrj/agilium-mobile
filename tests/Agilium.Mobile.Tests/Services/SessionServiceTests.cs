using Agilium.Mobile.Core.Models;
using Agilium.Mobile.Core.Services;
using Agilium.Mobile.Tests.TestDoubles;
using Microsoft.Extensions.Logging.Abstractions;

namespace Agilium.Mobile.Tests.Services;

public sealed class SessionServiceTests
{
    private static readonly CompanyOption Company = new() { CompanyId = "123", DisplayName = "Empresa X" };

    [Fact]
    public async Task StartSessionAsync_StoresTokenMetadataAndPermissions()
    {
        var clock = new FakeClock();
        var store = new FakeSecureTokenStore();
        var service = CreateService(store, clock);
        var token = JwtTestHelper.CreateToken(clock.UtcNow.AddMinutes(15), ["TAG:1011"]);

        var state = await service.StartSessionAsync(CreateOutcome(token), Company);

        Assert.True(service.IsAuthenticated);
        Assert.Equal(token, store.Tokens[ApiApplications.Manager]);
        Assert.NotNull(store.Metadata);
        Assert.Equal(Company.CompanyId, state.Company.CompanyId);
        Assert.True(state.HasPermission(SessionConstants.ReadPermissionTag));
        Assert.True(service.HasPermission(SessionConstants.ReadPermissionTag));
        Assert.Equal(TimeSpan.FromMinutes(15), service.RemainingTime);
    }

    [Fact]
    public async Task RestoreAsync_ReturnsValidStoredSession()
    {
        var clock = new FakeClock();
        var store = new FakeSecureTokenStore();
        var service = CreateService(store, clock);
        var token = JwtTestHelper.CreateToken(clock.UtcNow.AddMinutes(15), ["TAG:1011"]);
        await service.StartSessionAsync(CreateOutcome(token), Company);

        var restored = await CreateService(store, clock).RestoreAsync();

        Assert.NotNull(restored);
        Assert.Equal(token, restored!.AccessToken);
        Assert.Equal("Empresa X", restored.Company.DisplayName);
        Assert.True(restored.HasPermission(SessionConstants.ReadPermissionTag));
    }

    [Fact]
    public async Task RestoreAsync_ClearsExpiredSession()
    {
        var clock = new FakeClock();
        var store = new FakeSecureTokenStore();
        var service = CreateService(store, clock);
        var token = JwtTestHelper.CreateToken(clock.UtcNow.AddMinutes(15), ["TAG:1011"]);
        await service.StartSessionAsync(CreateOutcome(token), Company);
        clock.Advance(TimeSpan.FromMinutes(16));

        var restored = await CreateService(store, clock).RestoreAsync();

        Assert.Null(restored);
        Assert.Empty(store.Tokens);
        Assert.Null(store.Metadata);
    }

    [Fact]
    public async Task EvaluateExpiryAsync_RaisesWarningThenExpiresSession()
    {
        var clock = new FakeClock();
        var store = new FakeSecureTokenStore();
        var service = CreateService(store, clock);
        var token = JwtTestHelper.CreateToken(clock.UtcNow.AddMinutes(15), ["TAG:1011"]);
        await service.StartSessionAsync(CreateOutcome(token), Company);

        var expirations = new List<SessionExpirationStateEventArgs>();
        var expired = new List<SessionExpiredEventArgs>();
        service.ExpirationStateChanged += (_, e) => expirations.Add(e);
        service.Expired += (_, e) => expired.Add(e);

        clock.Advance(TimeSpan.FromMinutes(11));
        await service.EvaluateExpiryAsync();

        var warning = Assert.Single(expirations);
        Assert.True(warning.IsExpiringSoon);
        Assert.Equal(TimeSpan.FromMinutes(4), warning.Remaining);
        Assert.True(service.IsExpiringSoon);
        Assert.Empty(expired);

        clock.Advance(TimeSpan.FromMinutes(5));
        await service.EvaluateExpiryAsync();

        var expiration = Assert.Single(expired);
        Assert.Equal(SessionEndReason.Expired, expiration.Reason);
        Assert.Null(service.Current);
        Assert.Empty(store.Tokens);
        Assert.Equal(SessionEndReason.Expired, service.LastEndReason);

        await service.EvaluateExpiryAsync();
        Assert.Single(expired);
    }

    [Fact]
    public async Task HandleUnauthorizedAsync_EndsSessionOnceAndNotifies()
    {
        var clock = new FakeClock();
        var store = new FakeSecureTokenStore();
        var service = CreateService(store, clock);
        var token = JwtTestHelper.CreateToken(clock.UtcNow.AddMinutes(15), ["TAG:1011"]);
        await service.StartSessionAsync(CreateOutcome(token), Company);
        store.Tokens[ApiApplications.Pdv] = "pdv-token";

        var expired = new List<SessionExpiredEventArgs>();
        service.Expired += (_, e) => expired.Add(e);

        await service.HandleUnauthorizedAsync(ApiApplications.Manager);
        await service.HandleUnauthorizedAsync(ApiApplications.Manager);

        var args = Assert.Single(expired);
        Assert.Equal(SessionEndReason.Unauthorized, args.Reason);
        Assert.Null(service.Current);
        Assert.Empty(store.Tokens);
        Assert.Equal(SessionEndReason.Unauthorized, service.LastEndReason);
    }

    [Fact]
    public async Task HandleUnauthorizedAsync_ForPdv_OnlyClearsPdvToken()
    {
        var clock = new FakeClock();
        var store = new FakeSecureTokenStore();
        var service = CreateService(store, clock);
        var token = JwtTestHelper.CreateToken(clock.UtcNow.AddMinutes(15), ["TAG:1011"]);
        await service.StartSessionAsync(CreateOutcome(token), Company);
        store.Tokens[ApiApplications.Pdv] = "pdv-token";

        await service.HandleUnauthorizedAsync(ApiApplications.Pdv);

        Assert.True(service.IsAuthenticated);
        Assert.False(store.Tokens.ContainsKey(ApiApplications.Pdv));
        Assert.True(store.Tokens.ContainsKey(ApiApplications.Manager));
    }

    [Fact]
    public async Task EndSessionAsync_ClearsDataWithoutRaisingExpired()
    {
        var clock = new FakeClock();
        var store = new FakeSecureTokenStore();
        var service = CreateService(store, clock);
        var token = JwtTestHelper.CreateToken(clock.UtcNow.AddMinutes(15), ["TAG:1011"]);
        await service.StartSessionAsync(CreateOutcome(token), Company);

        var changed = new List<SessionChangedEventArgs>();
        var expired = new List<SessionExpiredEventArgs>();
        service.Changed += (_, e) => changed.Add(e);
        service.Expired += (_, e) => expired.Add(e);

        await service.EndSessionAsync(SessionEndReason.SwitchCompany);

        Assert.Empty(expired);
        Assert.Single(changed);
        Assert.Equal(SessionEndReason.SwitchCompany, changed[0].Reason);
        Assert.Null(service.Current);
        Assert.Empty(store.Tokens);
        Assert.Equal(SessionEndReason.SwitchCompany, service.LastEndReason);

        service.AcknowledgeEndReason();
        Assert.Null(service.LastEndReason);
    }

    [Fact]
    public async Task StartSessionAsync_RejectsFailedOutcome()
    {
        var service = CreateService(new FakeSecureTokenStore(), new FakeClock());
        var failed = LoginOutcome.Failure(new AppError("INVALID_CREDENTIALS", "x", "y"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.StartSessionAsync(failed, Company));
    }

    private static SessionService CreateService(FakeSecureTokenStore store, FakeClock clock) =>
        new(store, clock, NullLogger<SessionService>.Instance);

    private static LoginOutcome CreateOutcome(string token) => LoginOutcome.Success(
        new AuthenticatedUser
        {
            Id = 1,
            UserName = "maria",
            DisplayName = "Maria",
            CompanyId = 123,
            Roles = ["Gestor"],
            Permissions = ["TAG:1011"]
        },
        token);
}
