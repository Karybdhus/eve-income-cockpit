using System.Globalization;

using EveIncomeCockpit.Core.Wallet;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.Infrastructure.Wallet;

/// <summary>
/// Reads wallet exports with ESI's own field names, as EVE Tycoon writes them: one file of journal entries or
/// transactions per character, dates as Unix seconds. A file is taken whole or not at all; a malformed line
/// rejects it, so nothing half-read is stored.
/// </summary>
public static class WalletCsv
{
    internal static bool IsJournal(CsvTable table) => table.Has("ref_type") && table.Has("id");

    internal static bool IsTransactions(CsvTable table) => table.Has("transaction_id") && table.Has("journal_ref_id");

    internal static IReadOnlyList<JournalEntry> Journal(CsvTable table, long owner)
    {
        return table.Rows.Select((row, line) => Parse(line, () => new JournalEntry(
            Long(table.Value(row, "id")),
            owner,
            Date(table.Value(row, "date")),
            Required(table.Value(row, "ref_type")),
            OptionalDecimal(table.Value(row, "amount")),
            OptionalDecimal(table.Value(row, "balance")),
            OptionalLong(table.Value(row, "first_party_id")),
            OptionalLong(table.Value(row, "second_party_id")),
            OptionalLong(table.Value(row, "context_id")),
            Optional(table.Value(row, "context_id_type")),
            table.Value(row, "description"),
            Optional(table.Value(row, "reason")),
            OptionalDecimal(table.Value(row, "tax")),
            OptionalLong(table.Value(row, "tax_receiver_id"))))).ToList();
    }

    internal static IReadOnlyList<WalletTransaction> Transactions(CsvTable table, long owner)
    {
        return table.Rows.Select((row, line) => Parse(line, () => new WalletTransaction(
            Long(table.Value(row, "transaction_id")),
            owner,
            Date(table.Value(row, "date")),
            checked((int)Long(table.Value(row, "type_id"))),
            checked((int)Long(table.Value(row, "quantity"))),
            Decimal(table.Value(row, "unit_price")),
            Long(table.Value(row, "client_id")),
            Long(table.Value(row, "location_id")),
            Bool(table.Value(row, "is_buy")),
            Bool(table.Value(row, "is_personal")),
            Long(table.Value(row, "journal_ref_id"))))).ToList();
    }

    private static T Parse<T>(int line, Func<T> parse)
    {
        try
        {
            return parse();
        }
        catch (Exception error) when (error is FormatException or OverflowException)
        {
            // Line 1 is the header, so data line n is file line n + 2.
            throw new SyncImportException($"Line {line + 2} of the wallet export is not valid.", error);
        }
    }

    private static DateTimeOffset Date(string text)
    {
        return DateTimeOffset.FromUnixTimeSeconds(Long(text));
    }

    private static long Long(string text)
    {
        var value = long.Parse(text, NumberStyles.Integer, CultureInfo.InvariantCulture);

        return value > 0 || text == "0" ? value : throw new FormatException("Ids and counts must not be negative.");
    }

    private static decimal Decimal(string text)
    {
        return decimal.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
    }

    private static bool Bool(string text)
    {
        return bool.Parse(text);
    }

    private static string Required(string text)
    {
        return text.Length > 0 ? text : throw new FormatException("A required field is empty.");
    }

    private static string? Optional(string text) => text.Length > 0 ? text : null;

    private static long? OptionalLong(string text) => text.Length > 0 ? long.Parse(text, NumberStyles.Integer, CultureInfo.InvariantCulture) : null;

    private static decimal? OptionalDecimal(string text) => text.Length > 0 ? Decimal(text) : null;
}
