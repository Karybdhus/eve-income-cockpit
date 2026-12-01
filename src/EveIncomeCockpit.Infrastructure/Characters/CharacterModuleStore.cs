using System.Globalization;

using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Infrastructure.Storage;

namespace EveIncomeCockpit.Infrastructure.Characters;

/// <summary>
/// Which data modules the user selected per character. Selecting is local and needs no login;
/// a module is only synced once CCP granted its scopes through "grant permissions".
/// </summary>
public sealed class CharacterModuleStore(string databasePath, TimeProvider timeProvider)
{
    public IReadOnlyList<DataModule> EnabledFor(string characterId)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT module FROM character_modules WHERE character_id = $id ORDER BY module;";
        command.Parameters.AddWithValue("$id", characterId);
        using var reader = command.ExecuteReader();
        var modules = new List<DataModule>();

        while (reader.Read())
        {
            if (Enum.TryParse<DataModule>(reader.GetString(0), out var module))
            {
                modules.Add(module);
            }
        }

        return modules;
    }

    public void Enable(string characterId, DataModule module)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO character_modules VALUES ($id, $module, $now)
            ON CONFLICT (character_id, module) DO NOTHING;
            """;
        command.Parameters.AddWithValue("$id", characterId);
        command.Parameters.AddWithValue("$module", module.ToString());
        command.Parameters.AddWithValue("$now", timeProvider.GetUtcNow().ToString("O", CultureInfo.InvariantCulture));
        command.ExecuteNonQuery();
    }

    /// <summary>
    /// Deselects the module; it is no longer synced. Its scopes go away with the next "grant permissions";
    /// stored data stays.
    /// </summary>
    public void Disable(string characterId, DataModule module)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM character_modules WHERE character_id = $id AND module = $module;";
        command.Parameters.AddWithValue("$id", characterId);
        command.Parameters.AddWithValue("$module", module.ToString());
        command.ExecuteNonQuery();
    }

    public void DisableAll(string characterId)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM character_modules WHERE character_id = $id;";
        command.Parameters.AddWithValue("$id", characterId);
        command.ExecuteNonQuery();
    }
}
