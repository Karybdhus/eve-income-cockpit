using System.Globalization;

using EveIncomeCockpit.Infrastructure.Storage;

namespace EveIncomeCockpit.Infrastructure.Settings;

/// <summary>
/// Simple named settings in the local database (theme, zoom, layout preferences).
/// Never used for secrets: those are stored encrypted elsewhere.
/// </summary>
public sealed class AppSettingsStore(string databasePath, TimeProvider timeProvider)
{
    public string? Get(string name)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT value FROM app_settings WHERE name = $name;";
        command.Parameters.AddWithValue("$name", name);

        return command.ExecuteScalar() as string;
    }

    public void Set(string name, string value)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO app_settings VALUES ($name, $value, $now)
            ON CONFLICT (name) DO UPDATE SET value = excluded.value, updated_at = excluded.updated_at;
            """;
        command.Parameters.AddWithValue("$name", name);
        command.Parameters.AddWithValue("$value", value);
        command.Parameters.AddWithValue("$now", timeProvider.GetUtcNow().ToString("O", CultureInfo.InvariantCulture));
        command.ExecuteNonQuery();
    }
}
