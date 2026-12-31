using Agilium.Mobile.Core.Services;

namespace Agilium.Mobile.Services;

public sealed class MauiLocalPreferences : ILocalPreferences
{
    public string? GetString(string key)
    {
        var value = Preferences.Default.Get(key, string.Empty);
        return string.IsNullOrEmpty(value) ? null : value;
    }

    public void SetString(string key, string value) => Preferences.Default.Set(key, value);

    public void Remove(string key) => Preferences.Default.Remove(key);
}
