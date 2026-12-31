using System.Text.Json.Serialization;

namespace Agilium.Mobile.Core.Models;

public static class ApiApplications
{
    public const string Manager = "MANAGER";
    public const string Pdv = "PDV";
}

public sealed record LoginCredentials(string UserName, string Password, string CompanyId);

public sealed record LoginRequestDto
{
    [JsonPropertyName("application")]
    public string Application { get; init; } = ApiApplications.Manager;

    [JsonPropertyName("userName")]
    public string UserName { get; init; } = string.Empty;

    [JsonPropertyName("password")]
    public string Password { get; init; } = string.Empty;

    [JsonPropertyName("companyId")]
    public long CompanyId { get; init; }
}

public sealed record LoginResultDto
{
    [JsonPropertyName("succeeded")]
    public bool Succeeded { get; init; }

    [JsonPropertyName("user")]
    public AuthenticatedUser? User { get; init; }

    [JsonPropertyName("accessToken")]
    public string? AccessToken { get; init; }

    [JsonPropertyName("errorCode")]
    public string? ErrorCode { get; init; }

    [JsonPropertyName("requiresPasswordChange")]
    public bool RequiresPasswordChange { get; init; }
}

/// <summary>Erro orientado a acao exibido ao usuario (mensagens em pt-BR).</summary>
public sealed record AppError(string Code, string Title, string Message, bool RequiresRelogin = false);

public sealed record CompanyListResult(bool Succeeded, IReadOnlyList<CompanyOption> Companies, AppError? Error)
{
    public static CompanyListResult Success(IReadOnlyList<CompanyOption> companies) => new(true, companies, null);

    public static CompanyListResult Failure(AppError error) => new(false, [], error);
}

public sealed record LoginOutcome(
    AuthenticatedUser? User,
    string? AccessToken,
    AppError? Error,
    bool RequiresPasswordChange = false)
{
    public bool Succeeded => Error is null && User is not null && !string.IsNullOrWhiteSpace(AccessToken);

    public static LoginOutcome Success(AuthenticatedUser user, string accessToken) => new(user, accessToken, null);

    public static LoginOutcome Failure(AppError error, bool requiresPasswordChange = false) =>
        new(null, null, error, requiresPasswordChange);
}
