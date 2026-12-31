using System.Net;
using Agilium.Mobile.Core.Models;
using Agilium.Mobile.Core.Services;
using Agilium.Mobile.Tests.TestDoubles;
using Microsoft.Extensions.Logging.Abstractions;

namespace Agilium.Mobile.Tests.Services;

public sealed class AuthenticatedHttpHandlerTests
{
    [Fact]
    public async Task SendAsync_AddsBearerTokenForApplication()
    {
        var store = new FakeSecureTokenStore();
        store.Tokens[ApiApplications.Manager] = "manager-token";
        store.Tokens[ApiApplications.Pdv] = "pdv-token";
        var session = CreateSession(store);
        string? authorization = null;
        var handler = CreateHandler("MANAGER", store, session, request =>
        {
            authorization = request.Headers.Authorization?.ToString();
            return new HttpResponseMessage(HttpStatusCode.OK);
        });

        await new HttpClient(handler).GetAsync("http://localhost/api/v1/sales");

        Assert.Equal("Bearer manager-token", authorization);
    }

    [Fact]
    public async Task SendAsync_On401_EndsSessionAndRaisesExpired()
    {
        var clock = new FakeClock();
        var store = new FakeSecureTokenStore();
        var session = new SessionService(store, clock, NullLogger<SessionService>.Instance);
        var token = JwtTestHelper.CreateToken(clock.UtcNow.AddMinutes(15), ["TAG:1011"]);
        await session.StartSessionAsync(
            LoginOutcome.Success(new AuthenticatedUser { Id = 1, UserName = "maria", DisplayName = "Maria", CompanyId = 123 }, token),
            new CompanyOption { CompanyId = "123", DisplayName = "Empresa X" });
        var expiredRaised = false;
        session.Expired += (_, _) => expiredRaised = true;
        var handler = CreateHandler("MANAGER", store, session, _ => new HttpResponseMessage(HttpStatusCode.Unauthorized));

        var response = await new HttpClient(handler).GetAsync("http://localhost/api/v1/sales");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.True(expiredRaised);
        Assert.Null(session.Current);
        Assert.Empty(store.Tokens);
    }

    [Fact]
    public async Task SendAsync_OnPdv401_KeepsManagerSession()
    {
        var clock = new FakeClock();
        var store = new FakeSecureTokenStore();
        var session = new SessionService(store, clock, NullLogger<SessionService>.Instance);
        var token = JwtTestHelper.CreateToken(clock.UtcNow.AddMinutes(15), ["TAG:1011"]);
        await session.StartSessionAsync(
            LoginOutcome.Success(new AuthenticatedUser { Id = 1, UserName = "maria", DisplayName = "Maria", CompanyId = 123 }, token),
            new CompanyOption { CompanyId = "123", DisplayName = "Empresa X" });
        store.Tokens[ApiApplications.Pdv] = "pdv-token";
        var handler = CreateHandler("PDV", store, session, _ => new HttpResponseMessage(HttpStatusCode.Unauthorized));

        var response = await new HttpClient(handler).GetAsync("http://localhost/api/v1/pdv/operator/status");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.True(session.IsAuthenticated);
        Assert.False(store.Tokens.ContainsKey(ApiApplications.Pdv));
    }

    private static SessionService CreateSession(FakeSecureTokenStore store) =>
        new(store, new FakeClock(), NullLogger<SessionService>.Instance);

    private static AuthenticatedHttpHandler CreateHandler(
        string application,
        FakeSecureTokenStore store,
        ISessionService session,
        Func<HttpRequestMessage, HttpResponseMessage> responder) =>
        new(application, store, session, NullLogger<AuthenticatedHttpHandler>.Instance)
        {
            InnerHandler = new TerminalHandler(responder)
        };

    private sealed class TerminalHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;

        public TerminalHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
        {
            _responder = responder;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(_responder(request));
    }
}
