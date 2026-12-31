using Agilium.Mobile.Core.Services;

namespace Agilium.Mobile.Tests.TestDoubles;

public sealed class FakeLocalPreferences : ILocalPreferences
{
    private readonly Dictionary<string, string> _values = new(StringComparer.Ordinal);

    public string? GetString(string key) => _values.TryGetValue(key, out var value) ? value : null;

    public void SetString(string key, string value) => _values[key] = value;

    public void Remove(string key) => _values.Remove(key);
}
