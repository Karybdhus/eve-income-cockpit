using System.Globalization;

using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Infrastructure.Industry;

namespace EveIncomeCockpit.Infrastructure.Assets;

/// <summary>The item groups shipped with the app, regenerated with tools/SdeGroups.cs, and the parser of the group file.</summary>
public static class ItemGroupCatalog
{
    private const string ResourceName = "EveIncomeCockpit.Infrastructure.Assets.item-groups.tsv";

    private static readonly Lazy<string> ShippedText = new(ReadResource);

    public static string Shipped => ShippedText.Value;

    public static long ShippedBuild => SdeRecipeExtractor.BuildOf(Shipped) ?? 0;

    public static IReadOnlyList<ItemGroup> Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        return text.Split('\n')
            .Select(line => line.TrimEnd('\r'))
            .Where(line => line.Length > 0 && !line.StartsWith('#'))
            .Select(ParseLine)
            .ToList();
    }

    private static ItemGroup ParseLine(string line)
    {
        var fields = line.Split('\t');

        if (fields.Length != 4)
        {
            throw new InvalidDataException("Group line without id, category and both names.");
        }

        return new ItemGroup(int.Parse(fields[0], CultureInfo.InvariantCulture), int.Parse(fields[1], CultureInfo.InvariantCulture), fields[2], fields[3]);
    }

    private static string ReadResource()
    {
        using var stream = typeof(ItemGroupCatalog).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException("The shipped group file is missing.");
        using var reader = new StreamReader(stream);

        return reader.ReadToEnd();
    }
}
