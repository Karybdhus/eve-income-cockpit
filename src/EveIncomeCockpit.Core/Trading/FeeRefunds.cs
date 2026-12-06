using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.Core.Trading;

/// <summary>
/// Finds GM refunds of market broker fees, such as a fee paid for a mistyped price. A refund is a positive
/// gm_cash_transfer to an own character that pays back exactly one earlier broker fee of that character: a single
/// fee entry, or the broker fee with its SCC surcharge of the same second. Only an exact amount counts, because a GM
/// also pays out for other reasons; each fee is refunded at most once. A transfer between own characters is never a refund.
/// </summary>
public static class FeeRefunds
{
    private const string GmTransfer = "gm_cash_transfer";

    private static readonly HashSet<string> MarketFeeTypes = ["brokers_fee", "market_provider_tax"];

    public static IReadOnlyList<FeeRefund> Find(IEnumerable<JournalEntry> journal, IReadOnlySet<long> ownCharacterIds)
    {
        ArgumentNullException.ThrowIfNull(journal);
        ArgumentNullException.ThrowIfNull(ownCharacterIds);

        var entries = journal.ToList();
        var fees = RefundableFees(entries);
        var refunds = new List<FeeRefund>();

        foreach (var transfer in entries.Where(entry => IsGmCredit(entry, ownCharacterIds)).OrderBy(entry => entry.Date).ThenBy(entry => entry.Id))
        {
            var fee = fees.FirstOrDefault(candidate => candidate.Owner == transfer.OwnerCharacterId
                && candidate.At < transfer.Date && candidate.Amount == -transfer.Amount!.Value);

            if (fee is null)
            {
                continue;
            }

            fees.RemoveAll(candidate => candidate.Owner == fee.Owner && candidate.At == fee.At);
            refunds.Add(new FeeRefund(transfer.OwnerCharacterId, transfer.Id, transfer.Date, transfer.Amount!.Value));
        }

        return refunds;
    }

    private static bool IsGmCredit(JournalEntry entry, IReadOnlySet<long> ownCharacterIds)
    {
        var betweenOwn = entry.FirstPartyId is { } first && ownCharacterIds.Contains(first)
            && entry.SecondPartyId is { } second && ownCharacterIds.Contains(second);

        return entry.RefType == GmTransfer && entry.Amount > 0m && ownCharacterIds.Contains(entry.OwnerCharacterId) && !betweenOwn;
    }

    // Every single fee entry and every second with fee and surcharge, newest first, so a refund pays back the latest fee.
    private static List<Fee> RefundableFees(List<JournalEntry> entries)
    {
        var single = entries
            .Where(entry => MarketFeeTypes.Contains(entry.RefType) && entry.Amount < 0m)
            .Select(entry => new Fee(entry.OwnerCharacterId, entry.Date, entry.Amount!.Value))
            .ToList();
        var bySecond = single
            .GroupBy(fee => (fee.Owner, fee.At))
            .Where(group => group.Count() > 1)
            .Select(group => new Fee(group.Key.Owner, group.Key.At, group.Sum(fee => fee.Amount)));

        return [.. single.Concat(bySecond).OrderByDescending(fee => fee.At)];
    }

    private sealed record Fee(long Owner, DateTimeOffset At, decimal Amount);
}
