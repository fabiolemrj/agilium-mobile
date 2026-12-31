namespace Agilium.Mobile.Core.Models;

public sealed record SessionState(
    string AccessToken,
    AuthenticatedUser User,
    CompanyOption Company,
    DateTimeOffset ExpiresAtUtc,
    IReadOnlySet<string> Permissions)
{
    public bool HasPermission(string permission) => Permissions.Contains(permission);
}

public enum SessionEndReason
{
    None,
    UserRequested,
    SwitchCompany,
    Expired,
    Unauthorized
}

/// <summary>Metadados minimos persistidos junto ao token em armazenamento seguro.</summary>
public sealed record PersistedSession(AuthenticatedUser User, CompanyOption Company);

public static class SessionConstants
{
    /// <summary>Politica interina de leitura do Manager (ver docs/PROMPT_IMPLEMENTACAO_MOBILE.md).</summary>
    public const string ReadPermissionTag = "TAG:1011";

    public static readonly TimeSpan ExpiryWarningThreshold = TimeSpan.FromMinutes(5);
}
