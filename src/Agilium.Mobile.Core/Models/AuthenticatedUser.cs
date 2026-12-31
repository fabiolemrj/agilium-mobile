using System.Text.Json.Serialization;

namespace Agilium.Mobile.Core.Models;

public sealed record AuthenticatedUser
{
    [JsonPropertyName("id")]
    public long Id { get; init; }

    [JsonPropertyName("userName")]
    public string UserName { get; init; } = string.Empty;

    [JsonPropertyName("displayName")]
    public string DisplayName { get; init; } = string.Empty;

    [JsonPropertyName("companyId")]
    public long CompanyId { get; init; }

    [JsonPropertyName("roles")]
    public IReadOnlyList<string> Roles { get; init; } = [];

    [JsonPropertyName("permissions")]
    public IReadOnlyList<string> Permissions { get; init; } = [];
}
