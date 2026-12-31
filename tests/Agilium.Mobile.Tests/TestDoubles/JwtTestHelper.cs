using System.Text;
using System.Text.Json;

namespace Agilium.Mobile.Tests.TestDoubles;

public static class JwtTestHelper
{
    public static string CreateToken(
        DateTimeOffset expiresAt,
        IEnumerable<string>? permissions = null,
        string application = "MANAGER",
        long companyId = 123,
        long userId = 1,
        string userName = "tester",
        IEnumerable<string>? roles = null)
    {
        var payload = new Dictionary<string, object?>
        {
            ["sub"] = userId.ToString(),
            ["unique_name"] = userName,
            ["company_id"] = companyId.ToString(),
            ["application"] = application,
            ["exp"] = expiresAt.ToUnixTimeSeconds(),
            ["permission"] = permissions?.ToArray() ?? [],
            ["role"] = roles?.ToArray() ?? []
        };

        var header = Base64Url(Encoding.UTF8.GetBytes("{\"alg\":\"HS256\",\"typ\":\"JWT\"}"));
        var body = Base64Url(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(payload)));
        return $"{header}.{body}.signature";
    }

    public static string Base64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
