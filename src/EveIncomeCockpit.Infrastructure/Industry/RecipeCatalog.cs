using System.Globalization;

using EveIncomeCockpit.Core.Industry;

namespace EveIncomeCockpit.Infrastructure.Industry;

/// <summary>
/// Reads recipe files: the one shipped with the app (extracted from CCP's static data by tools/SdeRecipes.cs) and
/// downloaded newer ones.
/// </summary>
public static class RecipeCatalog
{
    private const string ResourceName = "EveIncomeCockpit.Infrastructure.Industry.recipes.tsv";

    private static readonly Lazy<string> ShippedText = new(ReadResource);

    public static string Shipped => ShippedText.Value;

    public static long ShippedBuild => SdeRecipeExtractor.BuildOf(Shipped) ?? 0;

    public static RecipeBook Load()
    {
        return Parse(Shipped);
    }

    public static RecipeBook Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        return new RecipeBook(text.Split('\n')
            .Where(line => line.Length > 0 && !line.StartsWith('#'))
            .Select(ParseLine));
    }

    private static Recipe ParseLine(string line)
    {
        var fields = line.TrimEnd('\r').Split('\t');

        if (fields.Length != 4)
        {
            throw new InvalidDataException("Recipe line without blueprint, activity, products and materials.");
        }

        var activity = fields[1] switch
        {
            "manufacturing" => IndustryActivity.Manufacturing,
            "reaction" => IndustryActivity.Reaction,
            _ => throw new InvalidDataException("Recipe with an unknown activity."),
        };

        return new Recipe(int.Parse(fields[0], CultureInfo.InvariantCulture), activity, Lines(fields[2]), Lines(fields[3]));
    }

    private static List<RecipeLine> Lines(string field)
    {
        return field.Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(pair => pair.Split(':'))
            .Select(parts => new RecipeLine(int.Parse(parts[0], CultureInfo.InvariantCulture), long.Parse(parts[1], CultureInfo.InvariantCulture)))
            .ToList();
    }

    private static string ReadResource()
    {
        using var stream = typeof(RecipeCatalog).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException("The shipped recipe file is missing.");
        using var reader = new StreamReader(stream);

        return reader.ReadToEnd();
    }
}
