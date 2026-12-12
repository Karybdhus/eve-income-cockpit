using System.Text.Json;

namespace EveIncomeCockpit.Infrastructure.Industry;

/// <summary>
/// One release of CCP's static data as listed by sde.evetech.net: its build and, per table, a version that changes
/// only when the table's data changes and the address of its JSON Lines file.
/// </summary>
public sealed record SdeRelease(string Release, long Build, IReadOnlyDictionary<string, SdeTable> Tables)
{
    public const string BuildTable = "_sde";

    /// <exception cref="JsonException">The listing is not in a shape the app knows.</exception>
    public static SdeRelease Parse(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            var tables = new Dictionary<string, SdeTable>(StringComparer.Ordinal);

            foreach (var table in root.GetProperty("tables").EnumerateObject())
            {
                var url = table.Value.GetProperty("jsonl").GetProperty("url").GetString()!;
                tables[table.Name] = new SdeTable(table.Value.GetProperty("version").GetString()!, new Uri(url));
            }

            return new SdeRelease(root.GetProperty("release").GetString()!, root.GetProperty("buildNumber").GetInt64(), tables);
        }
        catch (Exception error) when (error is KeyNotFoundException or InvalidOperationException or UriFormatException)
        {
            throw new JsonException("The static data listing has an unknown shape.", error);
        }
    }

    /// <summary>The tables of <paramref name="wanted"/> whose version differs from the one installed.</summary>
    public IReadOnlyList<string> ChangedSince(IReadOnlyDictionary<string, string> installed, IEnumerable<string> wanted)
    {
        ArgumentNullException.ThrowIfNull(installed);

        return wanted.Distinct(StringComparer.Ordinal)
            .Where(table => !Tables.TryGetValue(table, out var current) || installed.GetValueOrDefault(table) != current.Version)
            .ToList();
    }
}

/// <summary>One table of a static data release.</summary>
public sealed record SdeTable(string Version, Uri Url);
