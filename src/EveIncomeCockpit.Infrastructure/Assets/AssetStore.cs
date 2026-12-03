using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Infrastructure.Storage;

using Microsoft.Data.Sqlite;

namespace EveIncomeCockpit.Infrastructure.Assets;

/// <summary>
/// Stores asset scans as changes. The first scan of a character is its opening stock and is never
/// re-based later; every further scan only closes changed rows and adds new ones.
/// </summary>
public sealed class AssetStore(string databasePath)
{
    private const string ItemColumns =
        "item_id, type_id, location_id, location_kind, location_flag, quantity, is_singleton, is_blueprint_copy";

    /// <summary>Saves a complete scan. An unchanged scan only confirms the stored state.</summary>
    public void SaveScan(string characterId, DateTimeOffset observedAt, IReadOnlyCollection<AssetItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var transaction = connection.BeginTransaction();
        var latest = LatestScan(connection, characterId);
        var changes = AssetScanChanges.Between(ReadItems(connection, characterId, scanId: null), items);

        if (latest is not null && changes.IsEmpty)
        {
            UpdateConfirmed(connection, latest.ScanId, observedAt);
        }
        else
        {
            var scanId = InsertScan(connection, characterId, observedAt, isOpening: latest is null);
            AssetRows.CloseItems(connection, characterId, changes.RemovedItemIds, scanId);
            AssetRows.InsertItems(connection, characterId, changes.Added, scanId);
        }

        transaction.Commit();
    }

    public AssetScan? LatestScan(string characterId)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);

        return LatestScan(connection, characterId);
    }

    public IReadOnlyList<AssetItem> CurrentItems(string characterId)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);

        return ReadItems(connection, characterId, scanId: null);
    }

    /// <summary>The opening stock: the state of the character's first scan, rebuilt from the stored changes.</summary>
    public IReadOnlyList<AssetItem> OpeningItems(string characterId)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT MIN(scan_id) FROM asset_scans WHERE character_id = $character AND is_opening = 1;";
        command.Parameters.AddWithValue("$character", characterId);

        return command.ExecuteScalar() is long opening ? ReadItems(connection, characterId, opening) : [];
    }

    private static AssetScan? LatestScan(SqliteConnection connection, string characterId)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT scan_id, observed_at, confirmed_at, is_opening FROM asset_scans
            WHERE character_id = $character ORDER BY scan_id DESC LIMIT 1;
            """;
        command.Parameters.AddWithValue("$character", characterId);
        using var reader = command.ExecuteReader();

        return reader.Read()
            ? new AssetScan(reader.GetInt64(0), StoredValues.ParseDate(reader.GetString(1)), StoredValues.ParseDate(reader.GetString(2)), reader.GetInt64(3) == 1)
            : null;
    }

    // Without a scan id: the current rows. With one: the rows valid at that scan.
    private static List<AssetItem> ReadItems(SqliteConnection connection, string characterId, long? scanId)
    {
        using var command = connection.CreateCommand();
        command.CommandText = scanId is null
            ? $"SELECT {ItemColumns} FROM asset_items WHERE character_id = $character AND removed_scan_id IS NULL;"
            : $"""
               SELECT {ItemColumns} FROM asset_items WHERE character_id = $character AND added_scan_id <= $scan
               AND (removed_scan_id IS NULL OR removed_scan_id > $scan);
               """;
        command.Parameters.AddWithValue("$character", characterId);
        command.Parameters.AddWithValue("$scan", scanId ?? 0);

        return AssetRows.ReadItems(command);
    }

    private static long InsertScan(SqliteConnection connection, string characterId, DateTimeOffset observedAt, bool isOpening)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO asset_scans (character_id, observed_at, confirmed_at, is_opening)
            VALUES ($character, $observed, $observed, $opening) RETURNING scan_id;
            """;
        command.Parameters.AddWithValue("$character", characterId);
        command.Parameters.AddWithValue("$observed", StoredValues.Format(observedAt));
        command.Parameters.AddWithValue("$opening", isOpening ? 1 : 0);

        return (long)command.ExecuteScalar()!;
    }

    private static void UpdateConfirmed(SqliteConnection connection, long scanId, DateTimeOffset confirmedAt)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE asset_scans SET confirmed_at = MAX(confirmed_at, $confirmed) WHERE scan_id = $scan;";
        command.Parameters.AddWithValue("$confirmed", StoredValues.Format(confirmedAt));
        command.Parameters.AddWithValue("$scan", scanId);
        command.ExecuteNonQuery();
    }
}
