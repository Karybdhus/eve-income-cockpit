using System.Globalization;

using EveIncomeCockpit.Core.Wallet;
using EveIncomeCockpit.Infrastructure.Storage;

using Microsoft.Data.Sqlite;

namespace EveIncomeCockpit.Infrastructure.Wallet;

/// <summary>
/// Maps wallet records to and from table rows.
/// </summary>
internal static class WalletRows
{
    public const string JournalColumns =
        "character_id, ref_id, date, ref_type, amount, balance, first_party_id, second_party_id, "
        + "context_id, context_id_type, description, reason, tax, tax_receiver_id";

    /// <returns>1 when the entry was new, 0 when it was already stored.</returns>
    public static int InsertJournal(SqliteConnection connection, JournalEntry entry)
    {
        using var command = connection.CreateCommand();
        command.CommandText = $"""
            INSERT OR IGNORE INTO wallet_journal ({JournalColumns})
            VALUES ($character, $id, $date, $type, $amount, $balance, $first, $second, $context, $contextType,
                    $description, $reason, $tax, $taxReceiver);
            """;
        command.Parameters.AddWithValue("$character", Id(entry.OwnerCharacterId));
        command.Parameters.AddWithValue("$id", entry.Id);
        command.Parameters.AddWithValue("$date", StoredValues.Format(entry.Date));
        command.Parameters.AddWithValue("$type", entry.RefType);
        command.Parameters.AddWithValue("$amount", Nullable(entry.Amount));
        command.Parameters.AddWithValue("$balance", Nullable(entry.Balance));
        command.Parameters.AddWithValue("$first", (object?)entry.FirstPartyId ?? DBNull.Value);
        command.Parameters.AddWithValue("$second", (object?)entry.SecondPartyId ?? DBNull.Value);
        command.Parameters.AddWithValue("$context", (object?)entry.ContextId ?? DBNull.Value);
        command.Parameters.AddWithValue("$contextType", (object?)entry.ContextIdType ?? DBNull.Value);
        command.Parameters.AddWithValue("$description", entry.Description);
        command.Parameters.AddWithValue("$reason", (object?)entry.Reason ?? DBNull.Value);
        command.Parameters.AddWithValue("$tax", Nullable(entry.Tax));
        command.Parameters.AddWithValue("$taxReceiver", (object?)entry.TaxReceiverId ?? DBNull.Value);
        return command.ExecuteNonQuery();
    }

    /// <returns>1 when the transaction was new, 0 when it was already stored.</returns>
    public static int InsertTransaction(SqliteConnection connection, WalletTransaction row)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT OR IGNORE INTO wallet_transactions
            VALUES ($character, $id, $date, $type, $quantity, $price, $client, $location, $buy, $personal, $journal);
            """;
        command.Parameters.AddWithValue("$character", Id(row.OwnerCharacterId));
        command.Parameters.AddWithValue("$id", row.TransactionId);
        command.Parameters.AddWithValue("$date", StoredValues.Format(row.Date));
        command.Parameters.AddWithValue("$type", row.TypeId);
        command.Parameters.AddWithValue("$quantity", row.Quantity);
        command.Parameters.AddWithValue("$price", StoredValues.Format(row.UnitPrice));
        command.Parameters.AddWithValue("$client", row.ClientId);
        command.Parameters.AddWithValue("$location", row.LocationId);
        command.Parameters.AddWithValue("$buy", row.IsBuy ? 1 : 0);
        command.Parameters.AddWithValue("$personal", row.IsPersonal ? 1 : 0);
        command.Parameters.AddWithValue("$journal", row.JournalRefId);
        return command.ExecuteNonQuery();
    }

    public static JournalEntry ReadJournal(SqliteDataReader reader)
    {
        return new JournalEntry(
            Id: reader.GetInt64(1),
            OwnerCharacterId: long.Parse(reader.GetString(0), CultureInfo.InvariantCulture),
            Date: StoredValues.ParseDate(reader.GetString(2)),
            RefType: reader.GetString(3),
            Amount: OptionalDecimal(reader, 4),
            Balance: OptionalDecimal(reader, 5),
            FirstPartyId: OptionalLong(reader, 6),
            SecondPartyId: OptionalLong(reader, 7),
            ContextId: OptionalLong(reader, 8),
            ContextIdType: reader.IsDBNull(9) ? null : reader.GetString(9),
            Description: reader.GetString(10),
            Reason: reader.IsDBNull(11) ? null : reader.GetString(11),
            Tax: OptionalDecimal(reader, 12),
            TaxReceiverId: OptionalLong(reader, 13));
    }

    private static string Id(long characterId)
    {
        return characterId.ToString(CultureInfo.InvariantCulture);
    }

    private static object Nullable(decimal? value)
    {
        return value is { } known ? StoredValues.Format(known) : DBNull.Value;
    }

    private static decimal? OptionalDecimal(SqliteDataReader reader, int ordinal)
    {
        return reader.IsDBNull(ordinal) ? null : StoredValues.ParseDecimal(reader.GetString(ordinal));
    }

    private static long? OptionalLong(SqliteDataReader reader, int ordinal)
    {
        return reader.IsDBNull(ordinal) ? null : reader.GetInt64(ordinal);
    }
}
