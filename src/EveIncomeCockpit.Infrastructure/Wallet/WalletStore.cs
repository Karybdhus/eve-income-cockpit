using System.Globalization;

using EveIncomeCockpit.Core.Ratting;
using EveIncomeCockpit.Core.Wallet;
using EveIncomeCockpit.Infrastructure.Storage;

using Microsoft.Data.Sqlite;

namespace EveIncomeCockpit.Infrastructure.Wallet;

/// <summary>
/// Stores wallet data. Journal entries and transactions are immutable at CCP, so a repeated sync only adds
/// new ids and never overwrites or duplicates stored ones. Each batch is written in one transaction.
/// </summary>
public sealed class WalletStore(string databasePath, DataVersion? version = null)
{
    private readonly VersionedCache<List<JournalEntry>> _journal = new(version);

    public void SaveBalance(string characterId, DateTimeOffset observedAt, decimal balance)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT OR IGNORE INTO wallet_balances VALUES ($character, $observed, $balance);";
        command.Parameters.AddWithValue("$character", characterId);
        command.Parameters.AddWithValue("$observed", StoredValues.Format(observedAt));
        command.Parameters.AddWithValue("$balance", StoredValues.Format(balance));
        command.ExecuteNonQuery();
    }

    public decimal? LatestBalance(string characterId)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT balance FROM wallet_balances WHERE character_id = $character ORDER BY observed_at DESC LIMIT 1;
            """;
        command.Parameters.AddWithValue("$character", characterId);

        return command.ExecuteScalar() is string stored ? StoredValues.ParseDecimal(stored) : null;
    }

    /// <returns>How many entries were new; known ones are kept as they are.</returns>
    public int SaveJournal(IReadOnlyCollection<JournalEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var transaction = connection.BeginTransaction();
        var added = entries.Sum(entry => WalletRows.InsertJournal(connection, entry));

        transaction.Commit();

        return added;
    }

    /// <returns>How many transactions were new; known ones are kept as they are.</returns>
    public int SaveTransactions(IReadOnlyCollection<WalletTransaction> transactions)
    {
        ArgumentNullException.ThrowIfNull(transactions);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var transaction = connection.BeginTransaction();
        var added = transactions.Sum(row => WalletRows.InsertTransaction(connection, row));

        transaction.Commit();

        return added;
    }

    /// <summary>The newest stored transaction id, so the cursor stops once it reaches known history.</summary>
    public long? NewestTransactionId(string characterId)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT MAX(transaction_id) FROM wallet_transactions WHERE character_id = $character;";
        command.Parameters.AddWithValue("$character", characterId);

        return command.ExecuteScalar() is long id ? id : null;
    }

    /// <summary>Item types the character bought or sold on the market, so imported history gets names too.</summary>
    public IReadOnlyList<int> TransactionTypesOf(string characterId)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT DISTINCT type_id FROM wallet_transactions WHERE character_id = $character;";
        command.Parameters.AddWithValue("$character", characterId);
        using var reader = command.ExecuteReader();
        var typeIds = new List<int>();

        while (reader.Read())
        {
            typeIds.Add(reader.GetInt32(0));
        }

        return typeIds;
    }

    /// <summary>
    /// Item type and units of each market transaction in the range, keyed by its owner and transaction id. The journal
    /// names that id as context of the sale or of the buy order's escrow; the transaction's own journal reference points
    /// at a different entry and cannot link them.
    /// </summary>
    public IReadOnlyDictionary<(long OwnerCharacterId, long TransactionId), (int TypeId, long Quantity)> TradedItems(DateTimeOffset from, DateTimeOffset to)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT character_id, transaction_id, type_id, quantity FROM wallet_transactions
            WHERE date >= $from AND date < $to;
            """;
        command.Parameters.AddWithValue("$from", StoredValues.Format(from));
        command.Parameters.AddWithValue("$to", StoredValues.Format(to));
        using var reader = command.ExecuteReader();
        var items = new Dictionary<(long, long), (int, long)>();

        while (reader.Read())
        {
            items[(long.Parse(reader.GetString(0), CultureInfo.InvariantCulture), reader.GetInt64(1))] = (reader.GetInt32(2), reader.GetInt64(3));
        }

        return items;
    }

    /// <summary>The NPC types the character's bounties paid for, so their names and groups can be looked up.</summary>
    public IReadOnlyList<int> BountyNpcTypesOf(string characterId)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT reason FROM wallet_journal WHERE character_id = $character AND ref_type = 'bounty_prizes' AND reason IS NOT NULL;";
        command.Parameters.AddWithValue("$character", characterId);
        using var reader = command.ExecuteReader();
        var typeIds = new HashSet<int>();

        while (reader.Read())
        {
            typeIds.UnionWith(BountyKills.Parse(reader.GetString(0)).Select(kill => kill.TypeId));
        }

        return typeIds.ToList();
    }

    /// <summary>The skills the character bought, so the income page can name them.</summary>
    public IReadOnlyList<int> SkillTypesOf(string characterId)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT DISTINCT context_id FROM wallet_journal
            WHERE character_id = $character AND ref_type = 'skill_purchase' AND context_id_type = 'type_id' AND context_id IS NOT NULL;
            """;
        command.Parameters.AddWithValue("$character", characterId);
        using var reader = command.ExecuteReader();
        var typeIds = new List<int>();

        while (reader.Read())
        {
            typeIds.Add(checked((int)reader.GetInt64(0)));
        }

        return typeIds;
    }

    /// <summary>Oldest stored journal date of every character that has a journal.</summary>
    public IReadOnlyList<DateTimeOffset> OldestJournalEntryPerCharacter()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT MIN(date) FROM wallet_journal GROUP BY character_id;";

        using var reader = command.ExecuteReader();
        var starts = new List<DateTimeOffset>();

        while (reader.Read())
        {
            starts.Add(StoredValues.ParseDate(reader.GetString(0)));
        }

        return starts;
    }

    /// <summary>Oldest and newest stored journal date, or null without any entry.</summary>
    public (DateTimeOffset Oldest, DateTimeOffset Newest)? JournalRange()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT MIN(date), MAX(date) FROM wallet_journal;";

        using var reader = command.ExecuteReader();

        return reader.Read() && !reader.IsDBNull(0)
            ? (StoredValues.ParseDate(reader.GetString(0)), StoredValues.ParseDate(reader.GetString(1)))
            : null;
    }

    /// <summary>Journal entries of all characters in [from, to), newest first.</summary>
    /// <remarks>
    /// Several pages and the origin picture read the whole history after every sync. With a watched database the
    /// history is read once per change and each period is cut from it.
    /// </remarks>
    public IReadOnlyList<JournalEntry> Journal(DateTimeOffset from, DateTimeOffset to)
    {
        if (version is null)
        {
            return ReadJournal(from, to);
        }

        return _journal.Get([], () => ReadJournal(DateTimeOffset.MinValue, DateTimeOffset.MaxValue))
            .Where(entry => entry.Date >= from && entry.Date < to)
            .ToList();
    }

    private List<JournalEntry> ReadJournal(DateTimeOffset from, DateTimeOffset to)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = $"""
            SELECT {WalletRows.JournalColumns} FROM wallet_journal
            WHERE date >= $from AND date < $to ORDER BY date DESC, ref_id DESC;
            """;
        command.Parameters.AddWithValue("$from", StoredValues.Format(from));
        command.Parameters.AddWithValue("$to", StoredValues.Format(to));

        return ReadAll(command, WalletRows.ReadJournal);
    }

    private static List<T> ReadAll<T>(SqliteCommand command, Func<SqliteDataReader, T> read)
    {
        using var reader = command.ExecuteReader();
        var rows = new List<T>();

        while (reader.Read())
        {
            rows.Add(read(reader));
        }

        return rows;
    }
}
