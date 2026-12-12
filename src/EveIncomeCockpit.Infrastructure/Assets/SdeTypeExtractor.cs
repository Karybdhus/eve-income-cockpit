using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.Json;

using EveIncomeCockpit.Infrastructure.Industry;

namespace EveIncomeCockpit.Infrastructure.Assets;

/// <summary>
/// Turns CCP's static data export into the compact item type file: every published type and every NPC (whose bounties
/// name them) with its group, category, meta group, English and German name and the SDE build in the header. Used by the static data update and by tools/SdeUniverse.cs
/// for the shipped file.
/// </summary>
public static class SdeTypeExtractor
{
    private const int EntityCategory = 11;

    /// <exception cref="InvalidDataException">The export is not in a shape the extractor knows.</exception>
    public static string Extract(Stream zip)
    {
        try
        {
            using var archive = new ZipArchive(zip, ZipArchiveMode.Read);
            var output = new StringBuilder();
            output.Append(SdeRecipeExtractor.HeaderPrefix).Append(SdeRecipeExtractor.ReadBuild(archive)).Append(". type, group, category, meta group, English name, German name\n");
            var categories = SdeRecipeExtractor.ReadLines(archive, "groups.jsonl").Select(GroupCategory).ToDictionary(group => group.GroupId, group => group.CategoryId);

            foreach (var line in SdeRecipeExtractor.ReadLines(archive, "types.jsonl").Select(json => TypeLine(json, categories)).OfType<string>())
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

    private static (int GroupId, int CategoryId) GroupCategory(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        return (SdeRecipeExtractor.Key(root, "groupID").GetInt32(), root.GetProperty("categoryID").GetInt32());
    }

    private static string? TypeLine(string json, Dictionary<int, int> categories)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        var group = root.GetProperty("groupID").GetInt32();
        var isPublished = root.TryGetProperty("published", out var published) && published.GetBoolean();

        if (!categories.TryGetValue(group, out var category) || !(isPublished || category == EntityCategory) || !root.TryGetProperty("name", out var names))
        {
            return null;
        }

        var english = SdeNames.Clean(names.GetProperty("en").GetString());
        var german = names.TryGetProperty("de", out var de) ? SdeNames.Clean(de.GetString()) : "";
        var meta = root.TryGetProperty("metaGroupID", out var metaGroup) ? metaGroup.GetInt32().ToString(CultureInfo.InvariantCulture) : "";

        return english.Length == 0
            ? null
            : string.Join('\t', SdeRecipeExtractor.Key(root, "typeID").GetInt32().ToString(CultureInfo.InvariantCulture), group.ToString(CultureInfo.InvariantCulture),
                category.ToString(CultureInfo.InvariantCulture), meta, english, german.Length > 0 ? german : english);
    }
}
