using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.Json;

using EveIncomeCockpit.Infrastructure.Industry;

namespace EveIncomeCockpit.Infrastructure.Colonies;

/// <summary>
/// Turns CCP's static data export into the compact planetary schematic file: cycle time, output and inputs of every
/// factory recipe, with the SDE build in the header. Used by the static data update and by tools/SdeSchematics.cs.
/// </summary>
public static class SdeSchematicExtractor
{
    /// <exception cref="InvalidDataException">The export is not in a shape the extractor knows.</exception>
    public static string Extract(Stream zip)
    {
        try
        {
            return ExtractSchematics(zip);
        }
        catch (Exception error) when (error is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            throw new InvalidDataException("The static data export has an unknown shape.", error);
        }
    }

    private static string ExtractSchematics(Stream zip)
    {
        using var archive = new ZipArchive(zip, ZipArchiveMode.Read);
        var output = new StringBuilder();
        output.Append(SdeRecipeExtractor.HeaderPrefix).Append(SdeRecipeExtractor.ReadBuild(archive))
            .Append(". schematic, cycle seconds, output (type:quantity), inputs (type:quantity)\n");

        foreach (var line in SdeRecipeExtractor.ReadLines(archive, "planetSchematics.jsonl").Select(SchematicLine).OfType<string>())
        {
            output.Append(line).Append('\n');
        }

        return output.ToString();
    }

    // A schematic needs exactly one output; anything else is not a factory recipe the cockpit can follow.
    private static string? SchematicLine(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        var items = root.GetProperty("types").EnumerateArray()
            .Select(item => (Input: item.GetProperty("isInput").GetBoolean(), Type: SdeRecipeExtractor.Key(item, "typeID").GetInt32(), Quantity: item.GetProperty("quantity").GetInt64()))
            .ToList();
        var outputs = items.Where(item => !item.Input).ToList();

        if (outputs.Count != 1)
        {
            return null;
        }

        return string.Join('\t',
            SdeRecipeExtractor.Key(root, "schematicID").GetInt32().ToString(CultureInfo.InvariantCulture),
            root.GetProperty("cycleTime").GetInt32().ToString(CultureInfo.InvariantCulture),
            Pair(outputs[0].Type, outputs[0].Quantity),
            string.Join(',', items.Where(item => item.Input).OrderBy(item => item.Type).Select(item => Pair(item.Type, item.Quantity))));
    }

    private static string Pair(int type, long quantity)
    {
        return string.Create(CultureInfo.InvariantCulture, $"{type}:{quantity}");
    }
}
