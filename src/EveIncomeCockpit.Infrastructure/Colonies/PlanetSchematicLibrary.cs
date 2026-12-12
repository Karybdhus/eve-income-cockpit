using EveIncomeCockpit.Core.Colonies;
using EveIncomeCockpit.Infrastructure.Industry;

namespace EveIncomeCockpit.Infrastructure.Colonies;

/// <summary>
/// The planetary schematics in use: a downloaded file in the data folder when it is newer than the shipped one,
/// otherwise the shipped one. A damaged download is ignored, so factories can always be followed.
/// </summary>
public sealed class PlanetSchematicLibrary(string dataFolder) : IStaticDataFile
{
    public const string FileName = "planet-schematics.tsv";

    private IReadOnlyDictionary<int, PlanetSchematic>? _schematics;

    public string DownloadedPath => Path.Combine(dataFolder, FileName);

    public IReadOnlyList<string> Tables { get; } = ["planetSchematics"];

    public IReadOnlyDictionary<int, PlanetSchematic> Current => _schematics ?? Load();

    public string Extract(Stream zip)
    {
        return SdeSchematicExtractor.Extract(zip);
    }

    /// <summary>Reads the schematics again, for example after a download.</summary>
    public void Reload()
    {
        Load();
    }

    private IReadOnlyDictionary<int, PlanetSchematic> Load()
    {
        var schematics = Choose();
        _schematics = schematics;

        return schematics;
    }

    private IReadOnlyDictionary<int, PlanetSchematic> Choose()
    {
        try
        {
            if (File.Exists(DownloadedPath))
            {
                var text = File.ReadAllText(DownloadedPath);

                if (SdeRecipeExtractor.BuildOf(text) is { } build && build > PlanetSchematicCatalog.ShippedBuild)
                {
                    return PlanetSchematicCatalog.Parse(text);
                }
            }
        }
        catch (Exception error) when (error is IOException or InvalidDataException or FormatException)
        {
            // Fall back to the shipped schematics.
        }

        return PlanetSchematicCatalog.Parse(PlanetSchematicCatalog.Shipped);
    }
}
