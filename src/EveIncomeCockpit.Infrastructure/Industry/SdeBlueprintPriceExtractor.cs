using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.Json;

namespace EveIncomeCockpit.Infrastructure.Industry;

/// <summary>
/// Turns CCP's static data export into the compact blueprint price file: the base price of every published blueprint,
/// which is what an NPC seeds it for. Used by the static data update and by tools/SdeBlueprintPrices.cs for the
/// shipped file.
/// </summary>
public static class SdeBlueprintPriceExtractor
{
    private const int BlueprintCategory = 9;

    /// <exception cref="InvalidDataException">The export is not in a shape the extractor knows.</exception>
    public static string Extract(Stream zip)
    {
        try
        {
            using var archive = new ZipArchive(zip, ZipArchiveMode.Read);
            var blueprintGroups = SdeRecipeExtractor.ReadLines(archive, "groups.jsonl").Select(GroupCategory)
                .Where(group => group.CategoryId == BlueprintCategory).Select(group => group.GroupId).ToHashSet();
            var output = new StringBuilder();
            output.Append(SdeRecipeExtractor.HeaderPrefix).Append(SdeRecipeExtractor.ReadBuild(archive)).Append(". blueprint, NPC base price\n");

            foreach (var line in SdeRecipeExtractor.ReadLines(archive, "types.jsonl").Select(json => PriceLine(json, blueprintGroups)).OfType<string>())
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

    private static string? PriceLine(string json, HashSet<int> blueprintGroups)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        var isPublished = root.TryGetProperty("published", out var published) && published.GetBoolean();

        if (!isPublished || !blueprintGroups.Contains(root.GetProperty("groupID").GetInt32())
            || !root.TryGetProperty("basePrice", out var basePrice) || basePrice.GetDecimal() <= 0m)
        {
            return null;
        }

        return SdeRecipeExtractor.Key(root, "typeID").GetInt32().ToString(CultureInfo.InvariantCulture) + '\t' + basePrice.GetDecimal().ToString(CultureInfo.InvariantCulture);
    }
}
