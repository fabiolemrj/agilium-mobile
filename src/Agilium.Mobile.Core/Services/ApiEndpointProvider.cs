namespace Agilium.Mobile.Core.Services;

public sealed class ApiEndpointOptions
{
    public string DefaultManagerBaseUrl { get; init; } = string.Empty;

    public string DefaultPdvBaseUrl { get; init; } = string.Empty;
}

public interface IApiEndpointProvider
{
    Uri ManagerBaseUri { get; }

    Uri PdvBaseUri { get; }
}

public static class ApiEndpointUrl
{
    public static bool TryNormalize(string? input, out string normalized, out string? error)
    {
        normalized = string.Empty;
        error = null;

        if (string.IsNullOrWhiteSpace(input))
        {
            error = "Informe o endereço do servidor.";
            return false;
        }

        var trimmed = input.Trim().TrimEnd('/');
        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            error = "Endereço inválido. Use http:// ou https:// seguido do servidor (ex.: http://10.0.2.2:5179).";
            return false;
        }

        if (!trimmed.EndsWith("/api/v1", StringComparison.OrdinalIgnoreCase))
        {
            trimmed += "/api/v1";
        }

        normalized = trimmed + "/";
        return true;
    }
}

public sealed class ApiEndpointProvider : IApiEndpointProvider
{
    private readonly ILocalPreferences _preferences;
    private readonly ApiEndpointOptions _options;

    public ApiEndpointProvider(ILocalPreferences preferences, ApiEndpointOptions options)
    {
        _preferences = preferences;
        _options = options;
    }

    public Uri ManagerBaseUri => Resolve(_preferences.GetString(PreferenceKeys.ManagerBaseUrl), _options.DefaultManagerBaseUrl);

    public Uri PdvBaseUri => Resolve(_preferences.GetString(PreferenceKeys.PdvBaseUrl), _options.DefaultPdvBaseUrl);

    private static Uri Resolve(string? preferenceValue, string fallbackValue)
    {
        if (ApiEndpointUrl.TryNormalize(preferenceValue, out var normalized, out _)
            && Uri.TryCreate(normalized, UriKind.Absolute, out var preferenceUri))
        {
            return preferenceUri;
        }

        if (ApiEndpointUrl.TryNormalize(fallbackValue, out normalized, out _)
            && Uri.TryCreate(normalized, UriKind.Absolute, out var fallbackUri))
        {
            return fallbackUri;
        }

        throw new InvalidOperationException("Endereço base da API não configurado.");
    }
}
