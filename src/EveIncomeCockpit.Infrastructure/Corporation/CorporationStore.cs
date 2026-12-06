using System.Globalization;
using System.Text.Json;

using EveIncomeCockpit.Core.Corporation;
using EveIncomeCockpit.Infrastructure.Storage;

using Microsoft.Data.Sqlite;

namespace EveIncomeCockpit.Infrastructure.Corporation;

/// <summary>
/// Role checks, division names and balances and the journals of the corporations the user's characters may read.
/// Kept apart from the personal wallet. Journal entries are merged by id, so the history grows beyond ESI's 30 days.
/// </summary>
public sealed class CorporationStore(string databasePath)
{
    private const int DivisionCount = 7;

    public void SaveAccess(CorporationAccess access)
    {
        ArgumentNullException.ThrowIfNull(access);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        Execute(connection, """
            INSERT OR REPLACE INTO corp_access (character_id, corporation_id, corporation_name, roles, opens_finances, checked_at)
            VALUES ($character, $corporation, $name, $roles, $opens, $checked);
            """,
            ("$character", access.CharacterId.ToString(CultureInfo.InvariantCulture)), ("$corporation", access.CorporationId), ("$name", access.CorporationName),
            ("$roles", JsonSerializer.Serialize(access.Roles)), ("$opens", access.OpensFinances ? 1 : 0), ("$checked", StoredValues.Format(access.CheckedAt)));
    }

    /// <summary>A refused corporation request locks the stored finances of that character until its next successful check.</summary>
    public void WithdrawAccess(string characterId)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        Execute(connection, "UPDATE corp_access SET opens_finances = 0 WHERE character_id = $character;", ("$character", characterId));
    }

    public IReadOnlyList<CorporationAccess> Accesses()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT character_id, corporation_id, corporation_name, roles, opens_finances, checked_at FROM corp_access ORDER BY corporation_name;";
        using var reader = command.ExecuteReader();
        var accesses = new List<CorporationAccess>();

        while (reader.Read())
        {
            accesses.Add(new CorporationAccess(
                long.Parse(reader.GetString(0), CultureInfo.InvariantCulture), reader.GetInt64(1), reader.GetString(2),
                JsonSerializer.Deserialize<List<string>>(reader.GetString(3)) ?? [], reader.GetInt64(4) == 1, StoredValues.ParseDate(reader.GetString(5))));
        }

        return accesses;
    }

    public void SaveDivisionNames(long corporationId, IReadOnlyDictionary<int, string?> names)
    {
        ArgumentNullException.ThrowIfNull(names);

        SaveDivisions(corporationId, names.Select(pair => (pair.Key, "name", (object?)pair.Value)));
    }

    public void SaveBalances(long corporationId, IReadOnlyDictionary<int, decimal> balances)
    {
        ArgumentNullException.ThrowIfNull(balances);

        SaveDivisions(corporationId, balances.Select(pair => (pair.Key, "balance", (object?)StoredValues.Format(pair.Value))));
    }

    /// <summary>All seven divisions; a name or balance never read stays null.</summary>
    public IReadOnlyList<CorporationDivision> Divisions(long corporationId)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT division, name, balance FROM corp_divisions WHERE corporation_id = $corporation;";
        command.Parameters.AddWithValue("$corporation", corporationId);
        using var reader = command.ExecuteReader();
        var stored = new Dictionary<int, CorporationDivision>();

        while (reader.Read())
        {
            var division = reader.GetInt32(0);
            stored[division] = new CorporationDivision(
                division, reader.IsDBNull(1) ? null : reader.GetString(1), reader.IsDBNull(2) ? null : StoredValues.ParseDecimal(reader.GetString(2)));
        }

        return Enumerable.Range(1, DivisionCount).Select(division => stored.GetValueOrDefault(division) ?? new CorporationDivision(division, null, null)).ToList();
    }

    public void SaveJournal(IReadOnlyCollection<CorporationJournalEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var transaction = connection.BeginTransaction();

        foreach (var entry in entries)
        {
            Execute(connection, """
                INSERT OR REPLACE INTO corp_journal (corporation_id, division, id, date, ref_type, amount, first_party_id, second_party_id, description)
                VALUES ($corporation, $division, $id, $date, $ref, $amount, $first, $second, $description);
                """,
                ("$corporation", entry.CorporationId), ("$division", entry.Division), ("$id", entry.Id), ("$date", StoredValues.Format(entry.Date)),
                ("$ref", entry.RefType), ("$amount", entry.Amount is { } amount ? StoredValues.Format(amount) : null), ("$first", entry.FirstPartyId),
                ("$second", entry.SecondPartyId), ("$description", entry.Description));
        }

        transaction.Commit();
    }

    public IReadOnlyList<CorporationJournalEntry> Journal(long corporationId)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, division, date, ref_type, amount, first_party_id, second_party_id, description
            FROM corp_journal WHERE corporation_id = $corporation ORDER BY date DESC, id DESC;
            """;
        command.Parameters.AddWithValue("$corporation", corporationId);
        using var reader = command.ExecuteReader();
        var entries = new List<CorporationJournalEntry>();

        while (reader.Read())
        {
            entries.Add(new CorporationJournalEntry(
                reader.GetInt64(0), corporationId, reader.GetInt32(1), StoredValues.ParseDate(reader.GetString(2)), reader.GetString(3),
                reader.IsDBNull(4) ? null : StoredValues.ParseDecimal(reader.GetString(4)),
                reader.IsDBNull(5) ? null : reader.GetInt64(5), reader.IsDBNull(6) ? null : reader.GetInt64(6), reader.GetString(7)));
        }

        return entries;
    }

    private void SaveDivisions(long corporationId, IEnumerable<(int Division, string Column, object? Value)> values)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var transaction = connection.BeginTransaction();

        foreach (var (division, column, value) in values)
        {
            Execute(connection, "INSERT OR IGNORE INTO corp_divisions (corporation_id, division) VALUES ($corporation, $division);",
                ("$corporation", corporationId), ("$division", division));
            Execute(connection, $"UPDATE corp_divisions SET {column} = $value WHERE corporation_id = $corporation AND division = $division;",
                ("$corporation", corporationId), ("$division", division), ("$value", value));
        }

        transaction.Commit();
    }

    private static void Execute(SqliteConnection connection, string sql, params (string Name, object? Value)[] parameters)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;

        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        }

        command.ExecuteNonQuery();
    }
}
