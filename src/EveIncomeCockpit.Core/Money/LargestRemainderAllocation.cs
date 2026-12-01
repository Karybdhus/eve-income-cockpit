namespace EveIncomeCockpit.Core.Money;

/// <summary>
/// Splits an ISK amount into cent-exact shares by weight. The shares always sum to the
/// original amount; leftover cents go to the largest remainders, ties keep input order.
/// </summary>
public static class LargestRemainderAllocation
{
    private const decimal CentsPerIsk = 100m;

    public static IReadOnlyList<decimal> Allocate(decimal amount, IReadOnlyList<decimal> weights)
    {
        ValidateInput(amount, weights);

        var totalCents = ToCents(amount);
        var totalWeight = weights.Sum();
        var shares = weights.Select(weight => ExactShare(totalCents, weight, totalWeight)).ToList();

        var allocatedCents = shares.Select(share => decimal.Floor(share)).ToArray();
        var missingCents = totalCents - allocatedCents.Sum();
        DistributeMissingCents(allocatedCents, shares, missingCents);

        return allocatedCents.Select(cents => cents / CentsPerIsk).ToList();
    }

    private static void ValidateInput(decimal amount, IReadOnlyList<decimal> weights)
    {
        if (amount < 0m || decimal.Round(amount, 2) != amount)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "Amount must be a non-negative cent value.");
        }

        if (weights.Count == 0 || weights.Any(weight => weight < 0m) || weights.Sum() <= 0m)
        {
            throw new ArgumentException("Weights must be non-negative with a positive sum.", nameof(weights));
        }
    }

    private static decimal ToCents(decimal amount)
    {
        return amount * CentsPerIsk;
    }

    private static decimal ExactShare(decimal totalCents, decimal weight, decimal totalWeight)
    {
        return totalCents * weight / totalWeight;
    }

    private static void DistributeMissingCents(decimal[] allocatedCents, List<decimal> shares, decimal missingCents)
    {
        var byRemainder = shares
            .Select((share, index) => (Index: index, Remainder: share - decimal.Floor(share)))
            .OrderByDescending(entry => entry.Remainder)
            .ThenBy(entry => entry.Index)
            .Take((int)missingCents);

        foreach (var entry in byRemainder)
        {
            allocatedCents[entry.Index] += 1m;
        }
    }
}
