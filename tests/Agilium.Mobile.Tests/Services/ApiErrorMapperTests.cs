using System.Net;
using Agilium.Mobile.Core.Services;

namespace Agilium.Mobile.Tests.Services;

public sealed class ApiErrorMapperTests
{
    [Fact]
    public void FromApi_401_RequiresRelogin()
    {
        var error = ApiErrorMapper.FromApi(HttpStatusCode.Unauthorized, string.Empty);

        Assert.True(error.RequiresRelogin);
        Assert.Contains("sessão expirou", error.Message);
    }

    [Fact]
    public void FromApi_403_MentionsPermissionTag()
    {
        var error = ApiErrorMapper.FromApi(HttpStatusCode.Forbidden, string.Empty, "TAG:1011");

        Assert.Equal("Sem permissão", error.Title);
        Assert.Contains("TAG:1011", error.Message);
    }

    [Fact]
    public void FromApi_409_UsesApiMessage()
    {
        var error = ApiErrorMapper.FromApi(HttpStatusCode.Conflict, "{\"error\":\"SALE_CANCELLED\",\"message\":\"Venda já cancelada.\"}");

        Assert.Equal("Conflito de negócio", error.Title);
        Assert.Equal("Venda já cancelada.", error.Message);
        Assert.Equal("SALE_CANCELLED", error.Code);
    }

    [Fact]
    public void FromApi_404_ReturnsNotFoundMessage()
    {
        var error = ApiErrorMapper.FromApi(HttpStatusCode.NotFound, "{\"error\":\"SALE_NOT_FOUND\"}");

        Assert.Contains("não foi encontrado", error.Message);
    }

    [Fact]
    public void FromLogin_503_ExplainsDatabaseUnavailable()
    {
        var error = ApiErrorMapper.FromLogin(
            HttpStatusCode.ServiceUnavailable,
            "{\"error\":\"AUTHENTICATION_DATABASE_UNAVAILABLE\"}");

        Assert.Equal("Serviço indisponível", error.Title);
        Assert.Contains("banco de dados legado", error.Message);
    }

    [Fact]
    public void ApiEndpointUrl_NormalizesBaseAddress()
    {
        Assert.True(ApiEndpointUrl.TryNormalize("http://10.0.2.2:5179", out var normalized, out _));
        Assert.Equal("http://10.0.2.2:5179/api/v1/", normalized);

        Assert.True(ApiEndpointUrl.TryNormalize("https://api.agilium.com.br/api/v1/", out normalized, out _));
        Assert.Equal("https://api.agilium.com.br/api/v1/", normalized);

        Assert.False(ApiEndpointUrl.TryNormalize("ftp://servidor", out _, out var error));
        Assert.NotNull(error);
    }
}
