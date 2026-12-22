using EveIncomeCockpit.Core.Provenance;
using EveIncomeCockpit.Core.Wallet;
using EveIncomeCockpit.Infrastructure.Storage;

using Microsoft.Data.Sqlite;

namespace EveIncomeCockpit.Infrastructure.Provenance;

/// <summary>
/// Read-only queries the origin rules need from stored scans and transactions: each character's opening
/// quantities, the quantities of watched types at every measurement, and all market transactions.
/// </summary>
public sealed class ProvenanceSourceStore(string databasePath)
{
    private const string OpeningScan =
        "s.is_opening = 1 AND s.scan_id = (SELECT MIN(f.scan_id) FROM asset_scans f WHERE f.character_id = s.character_id AND f.is_opening = 1)";

    /// <summary>
    /// Every character's first scan, summed per type over all places (fitted, cargo, hangar alike). Blueprint copies
    /// are left out everywhere: they have no market price and are no stock for sale.
    /// </summary>
    public IReadOnlyList<CharacterQuantities> OpeningScans()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);

        return Scans(connection, OpeningScan, typeFilter: null).ToList();
    }

    /// <summary>
    /// Quantities of the given types at every scan of every character, plus a repeated point when a scan was
    /// later confirmed unchanged, so "still there" is a measurement too.
    /// </summary>
    public IReadOnlyList<CharacterQuantities> TrackedQuantities(IReadOnlyCollection<int> typeIds)
    {
        ArgumentNullException.ThrowIfNull(typeIds);

        if (typeIds.Count == 0)
        {
            return [];
        }

        using var connection = SqliteConnections.OpenReadWrite(databasePath);

        return Scans(connection, "1 = 1", typeIds).ToList();
    }

    /// <summary>
    /// A character's quantities at its last scan at or before the moment and its first scan after it; null when the
    /// moment is before its first scan or after its last one.
    /// </summary>
    public StockBracket? StockAround(string characterId, DateTimeOffset at)
    {
        ArgumentNullException.ThrowIfNull(characterId);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        var scans = ScanList(connection, "s.character_id = '" + Numeric(characterId) + "'");
        var before = scans.LastOrDefault(scan => scan.Observed <= at);
        var after = scans.FirstOrDefault(scan => scan.Observed > at);

        if (before.ScanId == 0 || after.ScanId == 0)
        {
            return null;
        }

        return new StockBracket(
            before.Observed, QuantitiesAt(connection, characterId, before.ScanId, typeFilter: null),
            after.Observed, QuantitiesAt(connection, characterId, after.ScanId, typeFilter: null));
    }

    /// <summary>Every item type the given characters held in any scan.</summary>
    public IReadOnlySet<int> TypesHeldBy(IReadOnlyCollection<string> characterIds)
    {
        ArgumentNullException.ThrowIfNull(characterIds);

        var types = new HashSet<int>();

        if (characterIds.Count == 0)
        {
            return types;
        }

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        var names = characterIds.Select((_, index) => "$c" + index.ToString(System.Globalization.CultureInfo.InvariantCulture)).ToList();
        command.CommandText = $"SELECT DISTINCT type_id FROM asset_items WHERE is_blueprint_copy = 0 AND character_id IN ({string.Join(",", names)});";

        foreach (var (name, characterId) in names.Zip(characterIds))
        {
            command.Parameters.AddWithValue(name, characterId);
        }

        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            types.Add(reader.GetInt32(0));
        }

        return types;
    }

    public IReadOnlyList<WalletTransaction> Transactions()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT transaction_id, character_id, date, type_id, quantity, unit_price, client_id, location_id, is_buy, is_personal, journal_ref_id
            FROM wallet_transactions ORDER BY date, transaction_id;
            """;
        using var reader = command.ExecuteReader();
        var transactions = new List<WalletTransaction>();

        while (reader.Read())
        {
            transactions.Add(new WalletTransaction(reader.GetInt64(0), long.Parse(reader.GetString(1), System.Globalization.CultureInfo.InvariantCulture),
                StoredValues.ParseDate(reader.GetString(2)), reader.GetInt32(3), reader.GetInt32(4), StoredValues.ParseDecimal(reader.GetString(5)),
                reader.GetInt64(6), reader.GetInt64(7), reader.GetInt64(8) == 1, reader.GetInt64(9) == 1, reader.GetInt64(10)));
        }

        return transactions;
    }

    // Character ids are numbers; parsing keeps anything else out of the query text.
    private static string Numeric(string characterId)
    {
        return long.Parse(characterId, System.Globalization.CultureInfo.InvariantCulture).ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    private static IEnumerable<CharacterQuantities> Scans(SqliteConnection connection, string scanFilter, IReadOnlyCollection<int>? typeFilter)
    {
        var scans = ScanList(connection, scanFilter);

        foreach (var (scanId, characterId, observed, confirmed, opening) in scans)
        {
            var quantities = QuantitiesAt(connection, characterId, scanId, typeFilter);
            yield return new CharacterQuantities(characterId, observed, opening, quantities);

            if (typeFilter is not null && confirmed > observed)
            {
                yield return new CharacterQuantities(characterId, confirmed, false, quantities);
            }
        }
    }

    private static List<(long ScanId, string CharacterId, DateTimeOffset Observed, DateTimeOffset Confirmed, bool Opening)> ScanList(
        SqliteConnection connection, string scanFilter)
    {
        using var command = connection.CreateCommand();
        command.CommandText = $"""
            SELECT s.scan_id, s.character_id, s.observed_at, s.confirmed_at, s.is_opening FROM asset_scans s
            WHERE {scanFilter}
            ORDER BY s.scan_id;
            """;
        using var reader = command.ExecuteReader();
        var scans = new List<(long, string, DateTimeOffset, DateTimeOffset, bool)>();

        while (reader.Read())
        {
            scans.Add((reader.GetInt64(0), reader.GetString(1), StoredValues.ParseDate(reader.GetString(2)),
                StoredValues.ParseDate(reader.GetString(3)), reader.GetInt64(4) == 1));
        }

        return scans;
    }

    private static Dictionary<int, long> QuantitiesAt(SqliteConnection connection, string characterId, long scanId, IReadOnlyCollection<int>? typeFilter)
    {
        using var command = connection.CreateCommand();
        var typeClause = typeFilter is null ? "" : $"AND type_id IN ({string.Join(",", typeFilter)})";
        command.CommandText = $"""
            SELECT type_id, SUM(quantity) FROM asset_items
            WHERE character_id = $character AND added_scan_id <= $scan AND (removed_scan_id IS NULL OR removed_scan_id > $scan)
                AND is_blueprint_copy = 0 {typeClause}
            GROUP BY type_id;
            """;
        command.Parameters.AddWithValue("$character", characterId);
        command.Parameters.AddWithValue("$scan", scanId);
        using var reader = command.ExecuteReader();
        var quantities = new Dictionary<int, long>();

        while (reader.Read())
        {
            quantities[reader.GetInt32(0)] = reader.GetInt64(1);
        }

        return quantities;
    }
}
