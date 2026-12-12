using System.Globalization;

namespace EveIncomeCockpit.Infrastructure.Industry;

/// <summary>
/// What an NPC seeds each blueprint original for: a downloaded file in the data folder when it is newer than the
/// shipped one (regenerated with tools/SdeBlueprintPrices.cs), otherwise the shipped one. Blueprint originals are
/// valued only with this price, never from the market (user, 2026-12-10).
/// </summary>
public sealed class BlueprintNpcPrices(string dataFolder) : IStaticDataFile
{
    public const string FileName = "blueprint-npc-prices.tsv";

    private const string ResourceName = "EveIncomeCockpit.Infrastructure.Industry.blueprint-npc-prices.tsv";

    private IReadOnlyDictionary<int, decimal>? _prices;

    public string DownloadedPath => Path.Combine(dataFolder, FileName);

    public IReadOnlyList<string> Tables { get; } = ["groups", "types"];

    public IReadOnlyDictionary<int, decimal> Current => _prices ?? Load();

    public string Extract(Stream zip)
    {
        return SdeBlueprintPriceExtractor.Extract(zip);
    }

    public void Reload()
    {
        Load();
    }

    public static IReadOnlyDictionary<int, decimal> Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        return text.Split('\n')
            .Select(line => line.TrimEnd('\r'))
            .Where(line => line.Length > 0 && !line.StartsWith('#'))
            .Select(line => line.Split('\t'))
            .ToDictionary(
                fields => int.Parse(fields[0], CultureInfo.InvariantCulture),
                fields => decimal.Parse(fields[1], NumberStyles.Number, CultureInfo.InvariantCulture));
    }

    private IReadOnlyDictionary<int, decimal> Load()
    {
        var prices = Choose();
        _prices = prices;

        return prices;
    }

    private IReadOnlyDictionary<int, decimal> Choose()
    {
        var shipped = Shipped();

        try
        {
            if (File.Exists(DownloadedPath))
            {
                var text = File.ReadAllText(DownloadedPath);

                if (SdeRecipeExtractor.BuildOf(text) > SdeRecipeExtractor.BuildOf(shipped))
                {
                    return Parse(text);
                }
            }
        }
        catch (Exception error) when (error is IOException or InvalidDataException or FormatException or IndexOutOfRangeException or ArgumentException)
        {
            // Fall back to the shipped prices.
        }

        return Parse(shipped);
    }

    private static string Shipped()
    {
        using var stream = typeof(BlueprintNpcPrices).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException("The shipped blueprint price file is missing.");
        using var reader = new StreamReader(stream);

        return reader.ReadToEnd();
    }
}
