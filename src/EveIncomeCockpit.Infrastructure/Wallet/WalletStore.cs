using EveIncomeCockpit.Core.Wallet;
using EveIncomeCockpit.Infrastructure.Storage;

using Microsoft.Data.Sqlite;

namespace EveIncomeCockpit.Infrastructure.Wallet;

/// <summary>
/// Stores wallet data. Journal entries and transactions are immutable at CCP, so a repeated sync only adds
/// new ids and never overwrites or duplicates stored ones. Each batch is written in one transaction.
/// </summary>
public sealed class WalletStore(string databasePath)
{
    public void SaveBalance(string characterId, DateTimeOffset observedAt, decimal balance)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT OR IGNORE INTO wallet_balances VALUES ($character, $observed, $balance);";
        command.Parameters.AddWithValue("$character", characterId);
        command.Parameters.AddWithValue("$observed", WalletValues.Format(observedAt));
        command.Parameters.AddWithValue("$balance", WalletValues.Format(balance));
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

        return command.ExecuteScalar() is string stored ? WalletValues.ParseDecimal(stored) : null;
    }

    public void SaveJournal(IReadOnlyCollection<JournalEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var transaction = connection.BeginTransaction();

        foreach (var entry in entries)
        {
            WalletRows.InsertJournal(connection, entry);
        }

        transaction.Commit();
    }

    public void SaveTransactions(IReadOnlyCollection<WalletTransaction> transactions)
    {
        ArgumentNullException.ThrowIfNull(transactions);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var transaction = connection.BeginTransaction();

        foreach (var row in transactions)
        {
            WalletRows.InsertTransaction(connection, row);
        }

        transaction.Commit();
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

    /// <summary>Oldest and newest stored journal date, or null without any entry.</summary>
    public (DateTimeOffset Oldest, DateTimeOffset Newest)? JournalRange()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT MIN(date), MAX(date) FROM wallet_journal;";

        using var reader = command.ExecuteReader();

        return reader.Read() && !reader.IsDBNull(0)
            ? (WalletValues.ParseDate(reader.GetString(0)), WalletValues.ParseDate(reader.GetString(1)))
            : null;
    }

    /// <summary>Journal entries of all characters in [from, to), newest first.</summary>
    public IReadOnlyList<JournalEntry> Journal(DateTimeOffset from, DateTimeOffset to)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = $"""
            SELECT {WalletRows.JournalColumns} FROM wallet_journal
            WHERE date >= $from AND date < $to ORDER BY date DESC, ref_id DESC;
            """;
        command.Parameters.AddWithValue("$from", WalletValues.Format(from));
        command.Parameters.AddWithValue("$to", WalletValues.Format(to));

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
