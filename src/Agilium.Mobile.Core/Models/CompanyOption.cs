using System.Text.Json.Serialization;

namespace Agilium.Mobile.Core.Models;

public sealed record CompanyOption
{
    [JsonPropertyName("companyId")]
    public string CompanyId { get; init; } = string.Empty;

    [JsonPropertyName("displayName")]
    public string DisplayName { get; init; } = string.Empty;
}
