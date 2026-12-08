using System.Globalization;

using EveIncomeCockpit.Core.Colonies;
using EveIncomeCockpit.Infrastructure.Industry;

namespace EveIncomeCockpit.Infrastructure.Colonies;

/// <summary>The planetary schematics shipped with the app, regenerated with tools/SdeSchematics.cs, and the parser of the file.</summary>
public static class PlanetSchematicCatalog
{
    private const string ResourceName = "EveIncomeCockpit.Infrastructure.Colonies.planet-schematics.tsv";

    private static readonly Lazy<string> ShippedText = new(ReadResource);

    public static string Shipped => ShippedText.Value;

    public static long ShippedBuild => SdeRecipeExtractor.BuildOf(Shipped) ?? 0;

    public static IReadOnlyDictionary<int, PlanetSchematic> Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        return text.Split('\n')
            .Select(line => line.TrimEnd('\r'))
            .Where(line => line.Length > 0 && !line.StartsWith('#'))
            .Select(ParseLine)
            .ToDictionary(schematic => schematic.SchematicId);
    }

    private static PlanetSchematic ParseLine(string line)
    {
        var fields = line.Split('\t');

        if (fields.Length != 4)
        {
            throw new InvalidDataException("Schematic line without id, cycle time, output and inputs.");
        }

        var seconds = int.Parse(fields[1], CultureInfo.InvariantCulture);

        if (seconds <= 0)
        {
            throw new InvalidDataException("Schematic without a cycle time.");
        }

        var inputs = fields[3].Length == 0 ? [] : fields[3].Split(',').Select(Item).ToList();

        return new PlanetSchematic(int.Parse(fields[0], CultureInfo.InvariantCulture), TimeSpan.FromSeconds(seconds), inputs, Item(fields[2]));
    }

    private static SchematicItem Item(string pair)
    {
        var parts = pair.Split(':');

        return parts.Length == 2
            ? new SchematicItem(int.Parse(parts[0], CultureInfo.InvariantCulture), long.Parse(parts[1], CultureInfo.InvariantCulture))
            : throw new InvalidDataException("Schematic item without type and quantity.");
    }

    private static string ReadResource()
    {
        using var stream = typeof(PlanetSchematicCatalog).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException("The shipped schematic file is missing.");
        using var reader = new StreamReader(stream);

        return reader.ReadToEnd();
    }
}
