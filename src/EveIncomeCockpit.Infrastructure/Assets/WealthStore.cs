using System.Globalization;

using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Infrastructure.Storage;

using Microsoft.Data.Sqlite;

namespace EveIncomeCockpit.Infrastructure.Assets;

/// <summary>
/// Wealth snapshots, at most one per character and hour: a later snapshot in the same hour replaces the
/// earlier one, other hours stay untouched. Unmeasured parts are stored as null, never as 0.
/// </summary>
public sealed class WealthStore(string databasePath)
{
    private const string SnapshotColumns = """
        character_id, observed_at, wallet, assets_total, assets_fallback, priced_stacks, unpriced_stacks,
        blueprint_copies, buy_escrow, sell_pending, hour
        """;

    public void Save(WealthSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        var hour = HourOf(snapshot.ObservedAt);
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var transaction = connection.BeginTransaction();
        WealthRows.DeleteHour(connection, snapshot.CharacterId, hour);
        WealthRows.InsertSnapshot(connection, snapshot, hour);
        WealthRows.InsertSlices(connection, snapshot, hour);
        transaction.Commit();
    }

    /// <summary>The newest snapshot per character at or before the given time.</summary>
    public IReadOnlyList<WealthSnapshot> LatestPerCharacter(DateTimeOffset atOrBefore)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = $"""
            SELECT {SnapshotColumns} FROM wealth_snapshots AS outer_row
            WHERE observed_at = (SELECT MAX(observed_at) FROM wealth_snapshots AS inner_row
                WHERE inner_row.character_id = outer_row.character_id AND inner_row.observed_at <= $until);
            """;
        command.Parameters.AddWithValue("$until", StoredValues.Format(atOrBefore));

        return Read(connection, command);
    }

    /// <summary>All snapshots in a time range, oldest first, for the history chart.</summary>
    public IReadOnlyList<WealthSnapshot> Between(DateTimeOffset from, DateTimeOffset until)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = $"""
            SELECT {SnapshotColumns} FROM wealth_snapshots
            WHERE observed_at >= $from AND observed_at <= $until ORDER BY observed_at;
            """;
        command.Parameters.AddWithValue("$from", StoredValues.Format(from));
        command.Parameters.AddWithValue("$until", StoredValues.Format(until));

        return Read(connection, command);
    }

    /// <summary>Oldest and newest snapshot time, or null without any snapshot.</summary>
    public (DateTimeOffset Oldest, DateTimeOffset Newest)? Range()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT MIN(observed_at), MAX(observed_at) FROM wealth_snapshots;";
        using var reader = command.ExecuteReader();

        return reader.Read() && !reader.IsDBNull(0)
            ? (StoredValues.ParseDate(reader.GetString(0)), StoredValues.ParseDate(reader.GetString(1)))
            : null;
    }

    private static List<WealthSnapshot> Read(SqliteConnection connection, SqliteCommand command)
    {
        var rows = WealthRows.ReadSnapshots(command);
        var slices = WealthRows.ReadSlices(connection);

        return rows.ConvertAll(row => row.ToSnapshot(slices.GetValueOrDefault((row.CharacterId, row.Hour))));
    }

    private static string HourOf(DateTimeOffset observedAt)
    {
        return observedAt.ToUniversalTime().ToString("yyyy-MM-ddTHH", CultureInfo.InvariantCulture);
    }
}
