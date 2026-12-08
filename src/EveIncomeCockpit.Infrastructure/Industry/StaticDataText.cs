namespace EveIncomeCockpit.Infrastructure.Industry;

/// <summary>
/// Picks the text of a static data file: the downloaded one in the data folder when it comes from a newer SDE build
/// than the shipped one, otherwise the shipped one. A damaged download is ignored.
/// </summary>
public static class StaticDataText
{
    public static T Choose<T>(string downloadedPath, string shipped, Func<string, T> parse)
    {
        ArgumentNullException.ThrowIfNull(shipped);
        ArgumentNullException.ThrowIfNull(parse);

        try
        {
            if (File.Exists(downloadedPath))
            {
                var text = File.ReadAllText(downloadedPath);

                if (SdeRecipeExtractor.BuildOf(text) is { } build && build > (SdeRecipeExtractor.BuildOf(shipped) ?? 0))
                {
                    return parse(text);
                }
            }
        }
        catch (Exception error) when (error is IOException or InvalidDataException or FormatException)
        {
            // Fall back to the shipped file.
        }

        return parse(shipped);
    }

    /// <summary>A file shipped inside the infrastructure assembly.</summary>
    public static string Shipped(string resourceName)
    {
        using var stream = typeof(StaticDataText).Assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"The shipped file {resourceName} is missing.");
        using var reader = new StreamReader(stream);

        return reader.ReadToEnd();
    }

    /// <summary>The data lines of a static data file, without its header.</summary>
    public static IEnumerable<string[]> Lines(string text, int fieldCount)
    {
        ArgumentNullException.ThrowIfNull(text);

        foreach (var line in text.Split('\n').Select(line => line.TrimEnd('\r')).Where(line => line.Length > 0 && !line.StartsWith('#')))
        {
            var fields = line.Split('\t');

            yield return fields.Length == fieldCount ? fields : throw new InvalidDataException($"Static data line without {fieldCount} fields.");
        }
    }
}
