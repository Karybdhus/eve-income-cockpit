using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.Json;

namespace EveIncomeCockpit.Infrastructure.Industry;

/// <summary>
/// Turns CCP's static data export (JSON Lines zip) into the compact recipe file: manufacturing and reaction recipes
/// only, one line per blueprint and activity, with the SDE build in the header. Used by the app's recipe update and
/// by tools/SdeRecipes.cs for the shipped file.
/// </summary>
public static class SdeRecipeExtractor
{
    public const string HeaderPrefix = "# CCP static data build ";

    /// <exception cref="InvalidDataException">The export is not in a shape the extractor knows.</exception>
    public static string Extract(Stream zip)
    {
        try
        {
            return ExtractRecipes(zip);
        }
        catch (Exception error) when (error is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            throw new InvalidDataException("The static data export has an unknown shape.", error);
        }
    }

    private static string ExtractRecipes(Stream zip)
    {
        using var archive = new ZipArchive(zip, ZipArchiveMode.Read);
        var build = ReadBuild(archive);
        var output = new StringBuilder();
        output.Append(HeaderPrefix).Append(build).Append(". blueprint, activity, products (type:quantity), materials (type:quantity)\n");

        foreach (var line in ReadLines(archive, "blueprints.jsonl").SelectMany(RecipeLines))
        {
            output.Append(line).Append('\n');
        }

        return output.ToString();
    }

    /// <summary>The SDE build a recipe file was made from, or null for text without a header.</summary>
    public static long? BuildOf(string recipeText)
    {
        ArgumentNullException.ThrowIfNull(recipeText);

        if (!recipeText.StartsWith(HeaderPrefix, StringComparison.Ordinal))
        {
            return null;
        }

        var digits = new string(recipeText.AsSpan(HeaderPrefix.Length).ToArray().TakeWhile(char.IsAsciiDigit).ToArray());

        return long.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var build) ? build : null;
    }

    internal static string ReadBuild(ZipArchive archive)
    {
        using var document = JsonDocument.Parse(ReadLines(archive, "_sde.jsonl").First());

        return document.RootElement.GetProperty("buildNumber").GetInt64().ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// A record's id: "_key" in the full export, the named field (e.g. "typeID") in single tables from sde.evetech.net.
    /// </summary>
    internal static JsonElement Key(JsonElement record, string idName)
    {
        return record.TryGetProperty("_key", out var key) ? key : record.GetProperty(idName);
    }

    internal static IEnumerable<string> ReadLines(ZipArchive archive, string name)
    {
        var entry = archive.GetEntry(name) ?? throw new InvalidDataException($"The SDE has no {name}.");
        using var reader = new StreamReader(entry.Open(), Encoding.UTF8);

        while (reader.ReadLine() is { } line)
        {
            if (line.Length > 0)
            {
                yield return line;
            }
        }
    }

    // Only activities that turn materials into products the cockpit can value: manufacturing and reactions.
    private static IEnumerable<string> RecipeLines(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        var blueprint = BlueprintIdOf(root);

        if (!root.TryGetProperty("activities", out var activities))
        {
            yield break;
        }

        foreach (var activity in new[] { "manufacturing", "reaction" })
        {
            if (activities.TryGetProperty(activity, out var recipe) && recipe.TryGetProperty("products", out var products)
                && recipe.TryGetProperty("materials", out var materials))
            {
                yield return string.Join('\t', blueprint.ToString(CultureInfo.InvariantCulture), activity, Pairs(products), Pairs(materials));
            }
        }
    }

    // Exports since December 2026 key a blueprint by "_key" only; older ones also had "blueprintTypeID".
    private static int BlueprintIdOf(JsonElement root)
    {
        return root.TryGetProperty("blueprintTypeID", out var id) ? id.GetInt32() : root.GetProperty("_key").GetInt32();
    }

    private static string Pairs(JsonElement list)
    {
        return string.Join(',', list.EnumerateArray()
            .Select(item => (Type: item.GetProperty("typeID").GetInt32(), Quantity: item.GetProperty("quantity").GetInt64()))
            .OrderBy(pair => pair.Type)
            .Select(pair => string.Create(CultureInfo.InvariantCulture, $"{pair.Type}:{pair.Quantity}")));
    }
}
