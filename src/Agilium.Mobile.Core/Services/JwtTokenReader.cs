using System.Text;
using System.Text.Json;
using Agilium.Mobile.Core.Models;

namespace Agilium.Mobile.Core.Services;

/// <summary>Le o payload do JWT sem validar assinatura (expiracao e claims de permissao).</summary>
public static class JwtTokenReader
{
    public static JwtPayload? TryRead(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return null;
        }

        var parts = token.Split('.');
        if (parts.Length < 2)
        {
            return null;
        }

        byte[] payloadBytes;
        try
        {
            payloadBytes = Base64UrlDecode(parts[1]);
        }
        catch (FormatException)
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(payloadBytes);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            DateTimeOffset? expiresAt = null;
            if (root.TryGetProperty("exp", out var expElement)
                && expElement.ValueKind == JsonValueKind.Number
                && expElement.TryGetInt64(out var seconds))
            {
                expiresAt = DateTimeOffset.FromUnixTimeSeconds(seconds);
            }

            return new JwtPayload(
                ReadString(root, "sub"),
                ReadString(root, "unique_name"),
                ReadStringOrNumber(root, "company_id"),
                ReadString(root, "application"),
                ReadStringSet(root, "role"),
                ReadStringSet(root, "permission"),
                expiresAt);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static byte[] Base64UrlDecode(string value)
    {
        var builder = new StringBuilder(value.Length + 4);
        foreach (var character in value)
        {
            builder.Append(character switch
            {
                '-' => '+',
                '_' => '/',
                _ => character
            });
        }

        switch (builder.Length % 4)
        {
            case 2:
                builder.Append("==");
                break;
            case 3:
                builder.Append('=');
                break;
        }

        return Convert.FromBase64String(builder.ToString());
    }

    private static string? ReadString(JsonElement root, string propertyName)
    {
        if (!root.TryGetProperty(propertyName, out var element))
        {
            return null;
        }

        return element.ValueKind switch
        {
            JsonValueKind.String => element.GetString(),
            JsonValueKind.Number => element.GetRawText(),
            _ => null
        };
    }

    private static string? ReadStringOrNumber(JsonElement root, string propertyName) => ReadString(root, propertyName);

    private static IReadOnlySet<string> ReadStringSet(JsonElement root, string propertyName)
    {
        var values = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (!root.TryGetProperty(propertyName, out var element))
        {
            return values;
        }

        if (element.ValueKind == JsonValueKind.String)
        {
            AddIfNotEmpty(values, element.GetString());
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String)
                {
                    AddIfNotEmpty(values, item.GetString());
                }
            }
        }

        return values;
    }

    private static void AddIfNotEmpty(ISet<string> values, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            values.Add(value.Trim());
        }
    }
}
