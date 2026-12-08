using System.Globalization;

using EveIncomeCockpit.Infrastructure.Storage;

using Microsoft.Data.Sqlite;

namespace EveIncomeCockpit.Infrastructure.Esi;

/// <summary>
/// Persists ESI responses per cache key in the local database. Bodies sit in a table of their own, so an unchanged
/// answer only rewrites its expiry and not the body.
/// </summary>
public sealed class EsiCacheStore(string databasePath)
{
    public EsiCacheEntry? Find(string cacheKey)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT body.body, entry.etag, entry.expires_at, entry.last_modified, entry.pages, entry.fetched_at
            FROM esi_cache entry JOIN esi_cache_bodies body ON body.cache_key = entry.cache_key
            WHERE entry.cache_key = $key;
            """;
        command.Parameters.AddWithValue("$key", cacheKey);

        using var reader = command.ExecuteReader();

        return reader.Read() ? ReadEntry(reader) : null;
    }

    public void Save(string cacheKey, EsiCacheEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO esi_cache_bodies VALUES ($key, $body)
            ON CONFLICT (cache_key) DO UPDATE SET body = excluded.body;
            INSERT INTO esi_cache VALUES ($key, $etag, $expires, $modified, $pages, $fetched)
            ON CONFLICT (cache_key) DO UPDATE SET
                etag = excluded.etag, expires_at = excluded.expires_at,
                last_modified = excluded.last_modified, pages = excluded.pages, fetched_at = excluded.fetched_at;
            """;
        command.Parameters.AddWithValue("$key", cacheKey);
        command.Parameters.AddWithValue("$body", entry.Body);
        command.Parameters.AddWithValue("$etag", (object?)entry.ETag ?? DBNull.Value);
        command.Parameters.AddWithValue("$expires", Format(entry.ExpiresAt));
        command.Parameters.AddWithValue("$modified", entry.LastModified is { } modified ? Format(modified) : DBNull.Value);
        command.Parameters.AddWithValue("$pages", entry.Pages);
        command.Parameters.AddWithValue("$fetched", Format(entry.FetchedAt));
        command.ExecuteNonQuery();
        transaction.Commit();
    }

    /// <summary>An unchanged answer: the stored body stays, only its version and expiry move on.</summary>
    public void SaveUnchanged(string cacheKey, EsiCacheEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE esi_cache SET etag = $etag, expires_at = $expires, last_modified = $modified
            WHERE cache_key = $key;
            """;
        command.Parameters.AddWithValue("$key", cacheKey);
        command.Parameters.AddWithValue("$etag", (object?)entry.ETag ?? DBNull.Value);
        command.Parameters.AddWithValue("$expires", Format(entry.ExpiresAt));
        command.Parameters.AddWithValue("$modified", entry.LastModified is { } modified ? Format(modified) : DBNull.Value);
        command.ExecuteNonQuery();
    }

    /// <summary>
    /// When the last cached character answer expires; until then a sync can only repeat known data. Public
    /// answers are left out: static data such as item types stays cached until the next downtime and would
    /// push the countdown many hours ahead, while public market data expires within minutes anyway.
    /// </summary>
    public DateTimeOffset? LatestCharacterExpiry()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT MAX(expires_at) FROM esi_cache WHERE cache_key NOT LIKE '{EsiRequest.PublicOwner}:%';";

        return command.ExecuteScalar() is string stored ? Parse(stored) : null;
    }

    public void Remove(string cacheKey)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM esi_cache WHERE cache_key = $key; DELETE FROM esi_cache_bodies WHERE cache_key = $key;";
        command.Parameters.AddWithValue("$key", cacheKey);
        command.ExecuteNonQuery();
    }

    private static EsiCacheEntry ReadEntry(SqliteDataReader reader)
    {
        return new EsiCacheEntry(
            Body: reader.GetString(0),
            ETag: reader.IsDBNull(1) ? null : reader.GetString(1),
            ExpiresAt: Parse(reader.GetString(2)),
            LastModified: reader.IsDBNull(3) ? null : Parse(reader.GetString(3)),
            Pages: reader.GetInt32(4),
            FetchedAt: Parse(reader.GetString(5)));
    }

    private static string Format(DateTimeOffset value)
    {
        return value.ToString("O", CultureInfo.InvariantCulture);
    }

    private static DateTimeOffset Parse(string value)
    {
        return DateTimeOffset.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
    }
}
