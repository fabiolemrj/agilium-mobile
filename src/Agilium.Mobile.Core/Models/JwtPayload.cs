namespace Agilium.Mobile.Core.Models;

public sealed record JwtPayload(
    string? Subject,
    string? UniqueName,
    string? CompanyId,
    string? Application,
    IReadOnlySet<string> Roles,
    IReadOnlySet<string> Permissions,
    DateTimeOffset? ExpiresAtUtc);
