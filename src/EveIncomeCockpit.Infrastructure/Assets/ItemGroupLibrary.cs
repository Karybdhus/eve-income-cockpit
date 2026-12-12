using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Infrastructure.Industry;

namespace EveIncomeCockpit.Infrastructure.Assets;

/// <summary>
/// The item groups in use: a downloaded file in the data folder when it is newer than the shipped one, otherwise the
/// shipped one. A damaged download is ignored, so every group of the game can always be chosen.
/// </summary>
public sealed class ItemGroupLibrary(string dataFolder) : IStaticDataFile
{
    public const string FileName = "item-groups.tsv";

    private IReadOnlyList<ItemGroup>? _groups;

    public string DownloadedPath => Path.Combine(dataFolder, FileName);

    public IReadOnlyList<ItemGroup> Current => _groups ?? Load();

    public IReadOnlyList<string> Tables { get; } = ["categories", "groups"];

    public string Extract(Stream zip)
    {
        return SdeGroupExtractor.Extract(zip);
    }

    /// <summary>Reads the groups again, for example after a download.</summary>
    public void Reload()
    {
        Load();
    }

    private IReadOnlyList<ItemGroup> Load()
    {
        var groups = Choose();
        _groups = groups;

        return groups;
    }

    private IReadOnlyList<ItemGroup> Choose()
    {
        try
        {
            if (File.Exists(DownloadedPath))
            {
                var text = File.ReadAllText(DownloadedPath);

                if (SdeRecipeExtractor.BuildOf(text) is { } build && build > ItemGroupCatalog.ShippedBuild)
                {
                    return ItemGroupCatalog.Parse(text);
                }
            }
        }
        catch (Exception error) when (error is IOException or InvalidDataException or FormatException)
        {
            // Fall back to the shipped groups.
        }

        return ItemGroupCatalog.Parse(ItemGroupCatalog.Shipped);
    }
}
