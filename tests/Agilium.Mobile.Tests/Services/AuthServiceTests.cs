using System.Net;
using System.Text.Json;
using Agilium.Mobile.Core.Models;
using Agilium.Mobile.Core.Services;
using Agilium.Mobile.Tests.TestDoubles;
using Microsoft.Extensions.Logging.Abstractions;

namespace Agilium.Mobile.Tests.Services;

public sealed class AuthServiceTests
{
    private const string ManagerBaseUrl = "http://localhost:5179/api/v1/";

    [Fact]
    public async Task GetCompaniesAsync_ReturnsCompaniesKeepingCompanyIdAsText()
    {
        var handler = new FakeHttpMessageHandler((_, _) => Task.FromResult(FakeHttpMessageHandler.Json(
            HttpStatusCode.OK,
            "[{\"companyId\":\"9007199254740993\",\"displayName\":\"Empresa X\"}]")));
        var service = CreateService(handler);

        var result = await service.GetCompaniesAsync();

        Assert.True(result.Succeeded);
        var company = Assert.Single(result.Companies);
        Assert.Equal("9007199254740993", company.CompanyId);
        Assert.Equal("Empresa X", company.DisplayName);
        Assert.Equal($"{ManagerBaseUrl}auth/companies", handler.Requests[0].RequestUri!.ToString());
    }

    [Fact]
    public async Task GetCompaniesAsync_Maps503CompanyListUnavailable()
    {
        var handler = new FakeHttpMessageHandler((_, _) => Task.FromResult(FakeHttpMessageHandler.Json(
            HttpStatusCode.ServiceUnavailable,
            "{\"error\":\"COMPANY_LIST_UNAVAILABLE\"}")));
        var service = CreateService(handler);

        var result = await service.GetCompaniesAsync();

        Assert.False(result.Succeeded);
        Assert.Equal("COMPANY_LIST_UNAVAILABLE", result.Error!.Code);
        Assert.Contains("indisponível", result.Error.Message);
    }

    [Fact]
    public async Task GetCompaniesAsync_MapsNetworkFailure()
    {
        var handler = new FakeHttpMessageHandler((_, _) => throw new HttpRequestException("boom"));
        var service = CreateService(handler);

        var result = await service.GetCompaniesAsync();

        Assert.False(result.Succeeded);
        Assert.Equal("NETWORK_ERROR", result.Error!.Code);
    }

    [Fact]
    public async Task LoginAsync_SendsExactContractWithNumericCompanyId()
    {
        var clock = new FakeClock();
        var token = JwtTestHelper.CreateToken(clock.UtcNow.AddMinutes(15), ["TAG:1011"]);
        var handler = new FakeHttpMessageHandler((_, _) => Task.FromResult(FakeHttpMessageHandler.Json(
            HttpStatusCode.OK,
            BuildLoginSuccessJson(token))));
        var service = CreateService(handler);

        var outcome = await service.LoginAsync(new LoginCredentials(" maria ", "segredo", "123"));

        Assert.True(outcome.Succeeded);
        Assert.Equal("maria", outcome.User!.UserName);
        Assert.Equal(token, outcome.AccessToken);
        Assert.Equal(HttpMethod.Post, handler.Requests[0].Method);
        Assert.Equal($"{ManagerBaseUrl}auth/login", handler.Requests[0].RequestUri!.ToString());
        using var document = JsonDocument.Parse(handler.RequestBodies[0]);
        var root = document.RootElement;
        Assert.Equal("MANAGER", root.GetProperty("application").GetString());
        Assert.Equal("maria", root.GetProperty("userName").GetString());
        Assert.Equal("segredo", root.GetProperty("password").GetString());
        Assert.Equal(JsonValueKind.Number, root.GetProperty("companyId").ValueKind);
        Assert.Equal(123, root.GetProperty("companyId").GetInt64());
    }

    [Fact]
    public async Task LoginAsync_Maps401ToInvalidCredentialsMessage()
    {
        var handler = new FakeHttpMessageHandler((_, _) => Task.FromResult(FakeHttpMessageHandler.Empty(HttpStatusCode.Unauthorized)));
        var service = CreateService(handler);

        var outcome = await service.LoginAsync(new LoginCredentials("maria", "errada", "123"));

        Assert.False(outcome.Succeeded);
        Assert.Equal("INVALID_CREDENTIALS", outcome.Error!.Code);
        Assert.Contains("Usuário, senha ou empresa inválidos", outcome.Error.Message);
    }

    [Fact]
    public async Task LoginAsync_Maps403PasswordChangeRequired()
    {
        var handler = new FakeHttpMessageHandler((_, _) => Task.FromResult(FakeHttpMessageHandler.Json(
            HttpStatusCode.Forbidden,
            "{\"succeeded\":false,\"errorCode\":\"PASSWORD_CHANGE_REQUIRED\",\"requiresPasswordChange\":true}")));
        var service = CreateService(handler);

        var outcome = await service.LoginAsync(new LoginCredentials("maria", "segredo", "123"));

        Assert.False(outcome.Succeeded);
        Assert.True(outcome.RequiresPasswordChange);
        Assert.Equal("PASSWORD_CHANGE_REQUIRED", outcome.Error!.Code);
        Assert.Contains("Altere sua senha", outcome.Error.Message);
    }

    [Fact]
    public async Task LoginAsync_Maps503MissingSigningKey()
    {
        var handler = new FakeHttpMessageHandler((_, _) => Task.FromResult(FakeHttpMessageHandler.Json(
            HttpStatusCode.ServiceUnavailable,
            "{\"error\":\"JWT_SIGNING_KEY_NOT_CONFIGURED\"}")));
        var service = CreateService(handler);

        var outcome = await service.LoginAsync(new LoginCredentials("maria", "segredo", "123"));

        Assert.False(outcome.Succeeded);
        Assert.Equal("JWT_SIGNING_KEY_NOT_CONFIGURED", outcome.Error!.Code);
    }

    [Fact]
    public async Task LoginAsync_RejectsNonNumericCompanyWithoutHttpCall()
    {
        var handler = new FakeHttpMessageHandler((_, _) => throw new InvalidOperationException("não deveria chamar HTTP"));
        var service = CreateService(handler);

        var outcome = await service.LoginAsync(new LoginCredentials("maria", "segredo", "abc"));

        Assert.False(outcome.Succeeded);
        Assert.Equal("VALIDATION", outcome.Error!.Code);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task LoginAsync_RejectsUnreadableToken()
    {
        var handler = new FakeHttpMessageHandler((_, _) => Task.FromResult(FakeHttpMessageHandler.Json(
            HttpStatusCode.OK,
            BuildLoginSuccessJson("token-sem-formato-jwt"))));
        var service = CreateService(handler);

        var outcome = await service.LoginAsync(new LoginCredentials("maria", "segredo", "123"));

        Assert.False(outcome.Succeeded);
        Assert.Equal("INVALID_TOKEN", outcome.Error!.Code);
    }

    [Fact]
    public async Task LoginAsync_MapsTimeout()
    {
        var handler = new FakeHttpMessageHandler((_, _) => throw new TaskCanceledException("timeout"));
        var service = CreateService(handler);

        var outcome = await service.LoginAsync(new LoginCredentials("maria", "segredo", "123"));

        Assert.False(outcome.Succeeded);
        Assert.Equal("TIMEOUT", outcome.Error!.Code);
    }

    private static string BuildLoginSuccessJson(string token) =>
        "{\"succeeded\":true,\"user\":{\"id\":1,\"userName\":\"maria\",\"displayName\":\"Maria\",\"companyId\":123," +
        "\"roles\":[\"Gestor\"],\"permissions\":[\"TAG:1011\"]},\"accessToken\":\"" + token +
        "\",\"errorCode\":null,\"requiresPasswordChange\":false}";

    private static AuthService CreateService(FakeHttpMessageHandler handler)
    {
        var provider = new ApiEndpointProvider(
            new FakeLocalPreferences(),
            new ApiEndpointOptions { DefaultManagerBaseUrl = ManagerBaseUrl, DefaultPdvBaseUrl = "http://localhost:5154/api/v1/" });
        return new AuthService(new HttpClient(handler), provider, NullLogger<AuthService>.Instance);
    }
}
