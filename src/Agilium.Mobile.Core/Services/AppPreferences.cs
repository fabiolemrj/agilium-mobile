using Agilium.Mobile.Core.Models;

namespace Agilium.Mobile.Core.Services;

public sealed class AppPreferences
{
    private readonly ILocalPreferences _preferences;

    public AppPreferences(ILocalPreferences preferences)
    {
        _preferences = preferences;
    }

    public string? LastCompanyId => _preferences.GetString(PreferenceKeys.LastCompanyId);

    public string? LastCompanyName => _preferences.GetString(PreferenceKeys.LastCompanyName);

    public string? ManagerBaseUrl => _preferences.GetString(PreferenceKeys.ManagerBaseUrl);

    public string? PdvBaseUrl => _preferences.GetString(PreferenceKeys.PdvBaseUrl);

    public void SaveLastCompany(CompanyOption company)
    {
        _preferences.SetString(PreferenceKeys.LastCompanyId, company.CompanyId);
        _preferences.SetString(PreferenceKeys.LastCompanyName, company.DisplayName);
    }

    public void SaveManagerBaseUrl(string normalizedUrl) => _preferences.SetString(PreferenceKeys.ManagerBaseUrl, normalizedUrl);

    public void SavePdvBaseUrl(string normalizedUrl) => _preferences.SetString(PreferenceKeys.PdvBaseUrl, normalizedUrl);
}
