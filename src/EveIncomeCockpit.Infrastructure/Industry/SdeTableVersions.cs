using System.Text.Json;

namespace EveIncomeCockpit.Infrastructure.Industry;

/// <summary>
/// The table versions the static data files in the data folder were built from, so the next update fetches only
/// tables that changed since. Missing or damaged means nothing is known and everything is fetched.
/// </summary>
public sealed class SdeTableVersions(string dataFolder)
{
    public const string FileName = "static-data-versions.json";

    public string FilePath => Path.Combine(dataFolder, FileName);

    /// <summary>The installed versions, or null before the first table-wise update.</summary>
    public IReadOnlyDictionary<string, string>? Installed()
    {
        try
        {
            if (!File.Exists(FilePath))
            {
                return null;
            }

            using var document = JsonDocument.Parse(File.ReadAllText(FilePath));

            return document.RootElement.EnumerateObject().ToDictionary(table => table.Name, table => table.Value.GetString()!, StringComparer.Ordinal);
        }
        catch (Exception error) when (error is IOException or JsonException or InvalidOperationException)
        {
            return null;
        }
    }

    public void Save(IReadOnlyDictionary<string, string> versions)
    {
        var temporary = FilePath + ".new";
        using (var stream = File.Create(temporary))
        using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
        {
            writer.WriteStartObject();

            foreach (var (table, version) in versions.OrderBy(pair => pair.Key, StringComparer.Ordinal))
            {
                writer.WriteString(table, version);
            }

            writer.WriteEndObject();
        }

        File.Move(temporary, FilePath, overwrite: true);
    }
}
