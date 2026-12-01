using System.Globalization;
using System.Text.Json;

using EveIncomeCockpit.Infrastructure.Sso;
using EveIncomeCockpit.Infrastructure.Storage;

using Microsoft.Data.Sqlite;

namespace EveIncomeCockpit.Infrastructure.Characters;

/// <summary>
/// Stores characters and their encrypted tokens. Plain tokens only exist in memory.
/// </summary>
public sealed class CharacterStore(string databasePath, TimeProvider timeProvider)
{
    private readonly CharacterModuleStore _modules = new(databasePath, timeProvider);

    public IReadOnlyList<CharacterRecord> List()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT character_id, name, owner_hash, granted_scopes, is_connected, connected_at FROM characters ORDER BY name;";

        return ReadRecords(command);
    }

    public CharacterRecord? Find(string characterId)
    {
        return List().FirstOrDefault(record => record.CharacterId == characterId);
    }

    /// <summary>
    /// Saves a verified login. A different owner hash means the character changed accounts:
    /// the new owner starts without the previous owner's enabled modules.
    /// </summary>
    public void SaveAuthorization(CharacterIdentity identity, TokenSet tokens)
    {
        var previousOwner = Find(identity.CharacterId)?.OwnerHash;

        if (previousOwner is not null && previousOwner != identity.OwnerHash)
        {
            _modules.DisableAll(identity.CharacterId);
        }

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO characters VALUES ($id, $name, $owner, $scopes, 1, $now, $access, $refresh, $expires)
            ON CONFLICT (character_id) DO UPDATE SET
                name = excluded.name, owner_hash = excluded.owner_hash, granted_scopes = excluded.granted_scopes,
                is_connected = 1, connected_at = excluded.connected_at, access_token_cipher = excluded.access_token_cipher,
                refresh_token_cipher = excluded.refresh_token_cipher, access_token_expires_at = excluded.access_token_expires_at;
            """;
        AddIdentity(command, identity);
        AddTokens(command, identity.CharacterId, tokens);
        command.ExecuteNonQuery();
    }

    public void UpdateName(string characterId, string name)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE characters SET name = $name WHERE character_id = $id;";
        command.Parameters.AddWithValue("$name", name);
        command.Parameters.AddWithValue("$id", characterId);
        command.ExecuteNonQuery();
    }

    public TokenSet? LoadTokens(string characterId)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT access_token_cipher, refresh_token_cipher, access_token_expires_at
            FROM characters WHERE character_id = $id AND is_connected = 1;
            """;
        command.Parameters.AddWithValue("$id", characterId);
        using var reader = command.ExecuteReader();

        return reader.Read() ? DecryptTokens(reader, characterId) : null;
    }

    /// <summary>Removes local credentials; history and enabled modules stay for a later reconnect.</summary>
    public void Disconnect(string characterId)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE characters SET is_connected = 0, access_token_cipher = NULL, refresh_token_cipher = NULL,
                access_token_expires_at = NULL
            WHERE character_id = $id;
            """;
        command.Parameters.AddWithValue("$id", characterId);
        command.ExecuteNonQuery();
    }

    private List<CharacterRecord> ReadRecords(SqliteCommand command)
    {
        using var reader = command.ExecuteReader();
        var records = new List<CharacterRecord>();

        while (reader.Read())
        {
            var characterId = reader.GetString(0);
            records.Add(new CharacterRecord(
                characterId,
                reader.GetString(1),
                reader.GetString(2),
                JsonSerializer.Deserialize<string[]>(reader.GetString(3)) ?? [],
                reader.GetInt64(4) == 1,
                DateTimeOffset.Parse(reader.GetString(5), CultureInfo.InvariantCulture),
                _modules.EnabledFor(characterId)));
        }

        return records;
    }

    private void AddIdentity(SqliteCommand command, CharacterIdentity identity)
    {
        command.Parameters.AddWithValue("$id", identity.CharacterId);
        command.Parameters.AddWithValue("$name", identity.Name);
        command.Parameters.AddWithValue("$owner", identity.OwnerHash);
        command.Parameters.AddWithValue("$scopes", JsonSerializer.Serialize(identity.GrantedScopes));
        command.Parameters.AddWithValue("$now", timeProvider.GetUtcNow().ToString("O", CultureInfo.InvariantCulture));
    }

    private static void AddTokens(SqliteCommand command, string characterId, TokenSet tokens)
    {
        command.Parameters.AddWithValue("$access", TokenProtector.Protect(tokens.AccessToken, characterId));
        command.Parameters.AddWithValue("$refresh", TokenProtector.Protect(tokens.RefreshToken, characterId));
        command.Parameters.AddWithValue("$expires", tokens.ExpiresAt.ToString("O", CultureInfo.InvariantCulture));
    }

    private static TokenSet? DecryptTokens(SqliteDataReader reader, string characterId)
    {
        if (reader.IsDBNull(0) || reader.IsDBNull(1) || reader.IsDBNull(2))
        {
            return null;
        }

        return new TokenSet(
            TokenProtector.Unprotect((byte[])reader.GetValue(0), characterId),
            TokenProtector.Unprotect((byte[])reader.GetValue(1), characterId),
            DateTimeOffset.Parse(reader.GetString(2), CultureInfo.InvariantCulture));
    }
}
