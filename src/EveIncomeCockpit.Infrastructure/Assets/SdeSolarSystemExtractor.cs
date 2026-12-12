using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.Json;

using EveIncomeCockpit.Infrastructure.Industry;

namespace EveIncomeCockpit.Infrastructure.Assets;

/// <summary>
/// Turns CCP's static data export into the compact solar system file: every system with its constellation, region,
/// security status and name, and the SDE build in the header. Used by the static data update and by
/// tools/SdeUniverse.cs for the shipped file.
/// </summary>
public static class SdeSolarSystemExtractor
{
    /// <exception cref="InvalidDataException">The export is not in a shape the extractor knows.</exception>
    public static string Extract(Stream zip)
    {
        try
        {
            using var archive = new ZipArchive(zip, ZipArchiveMode.Read);
            var output = new StringBuilder();
            output.Append(SdeRecipeExtractor.HeaderPrefix).Append(SdeRecipeExtractor.ReadBuild(archive)).Append(". system, constellation, region, security, name\n");

            foreach (var line in SdeRecipeExtractor.ReadLines(archive, "mapSolarSystems.jsonl").Select(SystemLine))
            {
                output.Append(line).Append('\n');
            }

            return output.ToString();
        }
        catch (Exception error) when (error is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            throw new InvalidDataException("The static data export has an unknown shape.", error);
        }
    }

    private static string SystemLine(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        return string.Join('\t',
            SdeRecipeExtractor.Key(root, "solarSystemID").GetInt64().ToString(CultureInfo.InvariantCulture),
            root.GetProperty("constellationID").GetInt64().ToString(CultureInfo.InvariantCulture),
            root.GetProperty("regionID").GetInt64().ToString(CultureInfo.InvariantCulture),
            root.GetProperty("securityStatus").GetDecimal().ToString(CultureInfo.InvariantCulture),
            SdeNames.Clean(root.GetProperty("name").GetProperty("en").GetString()));
    }
}
