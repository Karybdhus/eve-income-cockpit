using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.Core.Trading;

/// <summary>
/// A broker fee or SCC surcharge of a market order, negative, on the day it was paid. These are running costs
/// of trading, never tied to an item: a price change books a new fee that no order reference can explain.
/// </summary>
public sealed record BrokerFee(DateTimeOffset At, decimal Amount)
{
    private static readonly HashSet<string> RefTypes = ["brokers_fee", "market_provider_tax"];

    public static IReadOnlyList<BrokerFee> From(IEnumerable<JournalEntry> journal)
    {
        ArgumentNullException.ThrowIfNull(journal);

        return journal
            .Where(entry => RefTypes.Contains(entry.RefType) && entry.Amount is < 0m)
            .Select(entry => new BrokerFee(entry.Date, entry.Amount!.Value))
            .ToList();
    }
}
