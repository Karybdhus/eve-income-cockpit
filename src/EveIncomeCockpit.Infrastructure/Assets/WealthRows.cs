using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Infrastructure.Storage;

using Microsoft.Data.Sqlite;

namespace EveIncomeCockpit.Infrastructure.Assets;

/// <summary>
/// Maps wealth snapshots to and from their rows. Asset category slices live in their own table.
/// </summary>
internal static class WealthRows
{
    public static void DeleteHour(SqliteConnection connection, string characterId, string hour)
    {
        foreach (var table in new[] { "wealth_snapshots", "wealth_snapshot_slices" })
        {
            using var command = connection.CreateCommand();
            command.CommandText = $"DELETE FROM {table} WHERE character_id = $character AND hour = $hour;";
            command.Parameters.AddWithValue("$character", characterId);
            command.Parameters.AddWithValue("$hour", hour);
            command.ExecuteNonQuery();
        }
    }

    public static void InsertSnapshot(SqliteConnection connection, WealthSnapshot snapshot, string hour)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO wealth_snapshots VALUES ($character, $hour, $observed, $wallet, $assets, $fallback,
                $priced, $unpriced, $copies, $escrow, $pending);
            """;
        command.Parameters.AddWithValue("$character", snapshot.CharacterId);
        command.Parameters.AddWithValue("$hour", hour);
        command.Parameters.AddWithValue("$observed", StoredValues.Format(snapshot.ObservedAt));
        command.Parameters.AddWithValue("$wallet", Text(snapshot.Wallet));
        command.Parameters.AddWithValue("$assets", Text(snapshot.Assets?.Total));
        command.Parameters.AddWithValue("$fallback", Text(snapshot.Assets?.FallbackTotal));
        command.Parameters.AddWithValue("$priced", (object?)snapshot.Assets?.PricedStacks ?? DBNull.Value);
        command.Parameters.AddWithValue("$unpriced", (object?)snapshot.Assets?.UnpricedStacks ?? DBNull.Value);
        command.Parameters.AddWithValue("$copies", (object?)snapshot.Assets?.BlueprintCopies ?? DBNull.Value);
        command.Parameters.AddWithValue("$escrow", Text(snapshot.BuyEscrow));
        command.Parameters.AddWithValue("$pending", Text(snapshot.SellPending));
        command.ExecuteNonQuery();
    }

    public static void InsertSlices(SqliteConnection connection, WealthSnapshot snapshot, string hour)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT INTO wealth_snapshot_slices VALUES ($character, $hour, $category, $value);";

        foreach (var (category, value) in snapshot.Assets?.ByCategory ?? new Dictionary<WealthCategory, decimal>())
        {
            command.Parameters.Clear();
            command.Parameters.AddWithValue("$character", snapshot.CharacterId);
            command.Parameters.AddWithValue("$hour", hour);
            command.Parameters.AddWithValue("$category", category.ToString());
            command.Parameters.AddWithValue("$value", StoredValues.Format(value));
            command.ExecuteNonQuery();
        }
    }

    public static List<SnapshotRow> ReadSnapshots(SqliteCommand command)
    {
        using var reader = command.ExecuteReader();
        var rows = new List<SnapshotRow>();

        while (reader.Read())
        {
            rows.Add(new SnapshotRow(
                reader.GetString(0),
                reader.GetString(10),
                StoredValues.ParseDate(reader.GetString(1)),
                Decimal(reader, 2),
                Decimal(reader, 3),
                Decimal(reader, 4),
                reader.IsDBNull(5) ? 0 : reader.GetInt32(5),
                reader.IsDBNull(6) ? 0 : reader.GetInt32(6),
                reader.IsDBNull(7) ? 0 : reader.GetInt32(7),
                Decimal(reader, 8),
                Decimal(reader, 9)));
        }

        return rows;
    }

    public static Dictionary<(string Character, string Hour), Dictionary<WealthCategory, decimal>> ReadSlices(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT character_id, hour, category, value FROM wealth_snapshot_slices;";
        using var reader = command.ExecuteReader();
        var slices = new Dictionary<(string, string), Dictionary<WealthCategory, decimal>>();

        while (reader.Read())
        {
            var key = (reader.GetString(0), reader.GetString(1));

            if (!slices.TryGetValue(key, out var byCategory))
            {
                byCategory = [];
                slices[key] = byCategory;
            }

            byCategory[Enum.Parse<WealthCategory>(reader.GetString(2))] = StoredValues.ParseDecimal(reader.GetString(3));
        }

        return slices;
    }

    private static object Text(decimal? value)
    {
        return value is { } known ? StoredValues.Format(known) : DBNull.Value;
    }

    private static decimal? Decimal(SqliteDataReader reader, int ordinal)
    {
        return reader.IsDBNull(ordinal) ? null : StoredValues.ParseDecimal(reader.GetString(ordinal));
    }

    internal sealed record SnapshotRow(
        string CharacterId,
        string Hour,
        DateTimeOffset ObservedAt,
        decimal? Wallet,
        decimal? AssetsTotal,
        decimal? AssetsFallback,
        int Priced,
        int Unpriced,
        int Copies,
        decimal? BuyEscrow,
        decimal? SellPending)
    {
        public WealthSnapshot ToSnapshot(Dictionary<WealthCategory, decimal>? slices)
        {
            var assets = AssetsTotal is { } total
                ? new AssetValue(total, AssetsFallback ?? 0m, slices ?? [], Priced, Unpriced, Copies)
                : null;

            return new WealthSnapshot(CharacterId, ObservedAt, Wallet, assets, BuyEscrow, SellPending);
        }
    }
}
