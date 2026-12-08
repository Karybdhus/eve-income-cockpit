using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.Json;

using EveIncomeCockpit.Infrastructure.Industry;

namespace EveIncomeCockpit.Infrastructure.Assets;

/// <summary>
/// Turns CCP's static data export into the compact group file: every published item group of a published category,
/// with its English and German name and the SDE build in the header. Used by the recipe update and by
/// tools/SdeGroups.cs for the shipped file.
/// </summary>
public static class SdeGroupExtractor
{
    /// <exception cref="InvalidDataException">The export is not in a shape the extractor knows.</exception>
    public static string Extract(Stream zip)
    {
        try
        {
            return ExtractGroups(zip);
        }
        catch (Exception error) when (error is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            throw new InvalidDataException("The static data export has an unknown shape.", error);
        }
    }

    private static string ExtractGroups(Stream zip)
    {
        using var archive = new ZipArchive(zip, ZipArchiveMode.Read);
        var published = SdeRecipeExtractor.ReadLines(archive, "categories.jsonl").Select(Category).Where(category => category.Published)
            .Select(category => category.Id).ToHashSet();
        var output = new StringBuilder();
        output.Append(SdeRecipeExtractor.HeaderPrefix).Append(SdeRecipeExtractor.ReadBuild(archive)).Append(". group, category, English name, German name\n");

        foreach (var line in SdeRecipeExtractor.ReadLines(archive, "groups.jsonl").Select(json => GroupLine(json, published)).OfType<string>())
        {
            output.Append(line).Append('\n');
        }

        return output.ToString();
    }

    private static (int Id, bool Published) Category(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        return (root.GetProperty("_key").GetInt32(), root.TryGetProperty("published", out var published) && published.GetBoolean());
    }

    private static string? GroupLine(string json, HashSet<int> publishedCategories)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        var category = root.GetProperty("categoryID").GetInt32();

        if (!root.TryGetProperty("published", out var published) || !published.GetBoolean() || !publishedCategories.Contains(category))
        {
            return null;
        }

        var names = root.GetProperty("name");
        var english = Clean(names.GetProperty("en").GetString());
        var german = names.TryGetProperty("de", out var de) ? Clean(de.GetString()) : english;

        return string.Join('\t', root.GetProperty("_key").GetInt32().ToString(CultureInfo.InvariantCulture), category.ToString(CultureInfo.InvariantCulture),
            english, german.Length > 0 ? german : english);
    }

    // A tab or line break in a name would break the line format.
    private static string Clean(string? name)
    {
        return (name ?? "").Replace('\t', ' ').Replace('\n', ' ').Replace('\r', ' ').Trim();
    }
}
