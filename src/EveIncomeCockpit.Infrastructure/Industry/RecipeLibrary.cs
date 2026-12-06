using EveIncomeCockpit.Core.Industry;

namespace EveIncomeCockpit.Infrastructure.Industry;

/// <summary>
/// The recipes in use: a downloaded file in the data folder when it is newer than the shipped one, otherwise the
/// shipped one. A damaged download is ignored, so the app always has recipes.
/// </summary>
public sealed class RecipeLibrary(string dataFolder)
{
    public const string FileName = "recipes.tsv";

    private Loaded? _loaded;

    public string DownloadedPath => Path.Combine(dataFolder, FileName);

    public RecipeBook Current => (_loaded ?? Load()).Book;

    /// <summary>The SDE build of the recipes in use.</summary>
    public long Build => (_loaded ?? Load()).Build;

    /// <summary>Reads the recipes again, for example after a download.</summary>
    public void Reload()
    {
        Load();
    }

    // One object, so a reader on another thread never sees the book of one file with the build of another.
    private Loaded Load()
    {
        var (text, build) = Choose();
        var loaded = new Loaded(RecipeCatalog.Parse(text), build);
        _loaded = loaded;

        return loaded;
    }

    private (string Text, long Build) Choose()
    {
        try
        {
            if (File.Exists(DownloadedPath))
            {
                var text = File.ReadAllText(DownloadedPath);

                if (SdeRecipeExtractor.BuildOf(text) is { } build && build > RecipeCatalog.ShippedBuild)
                {
                    RecipeCatalog.Parse(text);
                    return (text, build);
                }
            }
        }
        catch (Exception error) when (error is IOException or InvalidDataException or FormatException)
        {
            // Fall back to the shipped recipes.
        }

        return (RecipeCatalog.Shipped, RecipeCatalog.ShippedBuild);
    }

    private sealed record Loaded(RecipeBook Book, long Build);
}
