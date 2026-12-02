using System.Globalization;
using System.Text.Json;

using EveIncomeCockpit.Core.Wallet;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.Infrastructure.Wallet;

/// <summary>
/// Validates ESI wallet responses and turns them into domain records. Anything malformed is rejected as a
/// whole; nothing half-parsed is stored. Numbers are read as decimal straight from the JSON text.
/// </summary>
public static class EsiWalletJson
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.Strict,
    };

    public static decimal ParseBalance(string body)
    {
        return decimal.TryParse(body.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var balance)
            ? balance
            : throw new SyncImportException("Wallet balance is not a number.");
    }

    public static IReadOnlyList<JournalEntry> ParseJournal(string body, long ownerCharacterId)
    {
        return Deserialize<JournalDto>(body, "journal").Select(dto => dto.ToEntry(ownerCharacterId)).ToList();
    }

    public static IReadOnlyList<WalletTransaction> ParseTransactions(string body, long ownerCharacterId)
    {
        return Deserialize<TransactionDto>(body, "transactions").Select(dto => dto.ToTransaction(ownerCharacterId)).ToList();
    }

    private static List<T> Deserialize<T>(string body, string what)
        where T : class
    {
        try
        {
            var items = JsonSerializer.Deserialize<List<T?>>(body, Options);

            if (items is null || !items.TrueForAll(item => item is not null))
            {
                throw new SyncImportException($"Wallet {what} must be a list of entries.");
            }

            return items.ConvertAll(item => item!);
        }
        catch (JsonException error)
        {
            throw new SyncImportException($"Wallet {what} is not valid ESI data.", error);
        }
    }

    private sealed record JournalDto(
        long Id,
        DateTimeOffset Date,
        string RefType,
        decimal? Amount,
        decimal? Balance,
        long? FirstPartyId,
        long? SecondPartyId,
        long? ContextId,
        string? ContextIdType,
        string? Description,
        string? Reason,
        decimal? Tax,
        long? TaxReceiverId)
    {
        public JournalEntry ToEntry(long owner)
        {
            if (Id <= 0 || Date == default || string.IsNullOrWhiteSpace(RefType))
            {
                throw new SyncImportException("Journal entry without id or type.");
            }

            return new JournalEntry(Id, owner, Date, RefType, Amount, Balance, FirstPartyId, SecondPartyId,
                ContextId, ContextIdType, Description ?? string.Empty, Reason, Tax, TaxReceiverId);
        }
    }

    private sealed record TransactionDto(
        long TransactionId,
        DateTimeOffset Date,
        int TypeId,
        int Quantity,
        decimal UnitPrice,
        long ClientId,
        long LocationId,
        bool IsBuy,
        bool IsPersonal,
        long JournalRefId)
    {
        public WalletTransaction ToTransaction(long owner)
        {
            if (TransactionId <= 0 || Date == default || TypeId <= 0 || Quantity <= 0)
            {
                throw new SyncImportException("Transaction without id, type or quantity.");
            }

            return new WalletTransaction(TransactionId, owner, Date, TypeId, Quantity, UnitPrice, ClientId,
                LocationId, IsBuy, IsPersonal, JournalRefId);
        }
    }
}
