using Agilium.Mobile.Core.Services;
using Agilium.Mobile.Tests.TestDoubles;

namespace Agilium.Mobile.Tests.Services;

public sealed class JwtTokenReaderTests
{
    [Fact]
    public void TryRead_ExtractsExpirationCompanyAndPermissionsFromArrayClaim()
    {
        var expiresAt = new DateTimeOffset(2026, 2, 1, 10, 0, 0, TimeSpan.Zero);
        var token = JwtTestHelper.CreateToken(expiresAt, ["TAG:1011", "TAG:2160"], companyId: 987, userName: "maria");

        var payload = JwtTokenReader.TryRead(token);

        Assert.NotNull(payload);
        Assert.Equal(expiresAt, payload!.ExpiresAtUtc);
        Assert.Equal("987", payload.CompanyId);
        Assert.Equal("maria", payload.UniqueName);
        Assert.Equal("MANAGER", payload.Application);
        Assert.Contains("TAG:1011", payload.Permissions);
        Assert.Contains("TAG:2160", payload.Permissions);
    }

    [Fact]
    public void TryRead_AcceptsSingleStringPermissionClaim()
    {
        var header = JwtTestHelper.Base64Url("{\"alg\":\"HS256\"}"u8.ToArray());
        var body = JwtTestHelper.Base64Url("{\"exp\":1893456000,\"permission\":\"TAG:1011\"}"u8.ToArray());

        var payload = JwtTokenReader.TryRead($"{header}.{body}.sig");

        Assert.NotNull(payload);
        Assert.Single(payload!.Permissions);
        Assert.Contains("TAG:1011", payload.Permissions);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-jwt")]
    [InlineData("a.b")]
    public void TryRead_ReturnsNullForInvalidTokens(string? token)
    {
        Assert.Null(JwtTokenReader.TryRead(token));
    }
}
