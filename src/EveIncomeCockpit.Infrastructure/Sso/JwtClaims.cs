using System.Text.Json;

namespace EveIncomeCockpit.Infrastructure.Sso;

/// <summary>
/// Reads JWT claims that may be absent, a single string, or an array of strings.
/// </summary>
internal static class JwtClaims
{
    public static string? String(JsonElement element, string name)
    {
        return element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
    }

    public static List<string> StringList(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var value))
        {
            return [];
        }

        return value.ValueKind switch
        {
            JsonValueKind.String => [value.GetString()!],
            JsonValueKind.Array => ArrayStrings(value),
            _ => [],
        };
    }

    private static List<string> ArrayStrings(JsonElement array)
    {
        return array
            .EnumerateArray()
            .Where(item => item.ValueKind == JsonValueKind.String)
            .Select(item => item.GetString()!)
            .ToList();
    }
}
