namespace EveIncomeCockpit.Core.Provenance;

/// <summary>
/// ISK paid to someone else in a direct trade buys what showed up unexplained at the first measurement after it.
/// Several item types share the amount by their market value, or by quantity when no value is known.
/// </summary>
public static class DropPricing
{
    public static IReadOnlyDictionary<(int TypeId, DateTimeOffset FirstSeen), decimal> Of(
        IReadOnlyList<DropCandidate> drops, IEnumerable<(DateTimeOffset At, decimal Paid)> payments, Func<int, decimal?> unitValue)
    {
        ArgumentNullException.ThrowIfNull(drops);
        ArgumentNullException.ThrowIfNull(payments);
        ArgumentNullException.ThrowIfNull(unitValue);

        var prices = new Dictionary<(int, DateTimeOffset), decimal>();

        foreach (var (at, paid) in payments.Where(payment => payment.Paid > 0m))
        {
            var bought = FirstAfter(drops, at);

            foreach (var (drop, share) in Shares(bought, unitValue))
            {
                prices[(drop.TypeId, drop.FirstSeen)] = prices.GetValueOrDefault((drop.TypeId, drop.FirstSeen)) + paid * share;
            }
        }

        return prices;
    }

    private static List<DropCandidate> FirstAfter(IReadOnlyList<DropCandidate> drops, DateTimeOffset at)
    {
        var later = drops.Where(drop => drop.FirstSeen >= at).ToList();

        if (later.Count == 0)
        {
            return later;
        }

        var first = later.Min(drop => drop.FirstSeen);

        return later.Where(drop => drop.FirstSeen == first).ToList();
    }

    private static IEnumerable<(DropCandidate Drop, decimal Share)> Shares(List<DropCandidate> bought, Func<int, decimal?> unitValue)
    {
        var values = bought.Select(drop => unitValue(drop.TypeId) * drop.Quantity).ToList();
        var byValue = values.TrueForAll(value => value > 0m);
        var weights = byValue ? values.Select(value => value!.Value).ToList() : bought.Select(drop => (decimal)drop.Quantity).ToList();
        var total = weights.Sum();

        return total <= 0m ? [] : bought.Select((drop, index) => (drop, weights[index] / total));
    }
}
