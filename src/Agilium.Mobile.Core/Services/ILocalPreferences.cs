namespace Agilium.Mobile.Core.Services;

/// <summary>Preferencias locais nao sensiveis (nunca senha ou token).</summary>
public interface ILocalPreferences
{
    string? GetString(string key);

    void SetString(string key, string value);

    void Remove(string key);
}

public static class PreferenceKeys
{
    public const string LastCompanyId = "agilium.lastCompanyId";
    public const string LastCompanyName = "agilium.lastCompanyName";
    public const string ManagerBaseUrl = "agilium.api.managerBaseUrl";
    public const string PdvBaseUrl = "agilium.api.pdvBaseUrl";
    public const string Theme = "agilium.theme";
    public const string HideSensitiveValues = "agilium.hideSensitiveValues";
    public const string BiometricUnlockEnabled = "agilium.biometricUnlockEnabled";
}
