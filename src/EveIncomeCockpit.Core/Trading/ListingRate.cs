namespace EveIncomeCockpit.Core.Trading;

/// <summary>
/// Tells a listing fee from a price-change fee by its rate (fee per order value). A full listing is the highest
/// rate that a fair share of the orders of a character at one location share (all of them when there are only one
/// or two); a price change costs only a fraction of it. Rates above 10 % or a few outliers far above (a fee booked
/// in the same second as an unrelated order) are no reference, and a rate far from the reference is no listing.
/// Without a reference nothing is tied to an order.
/// </summary>
public static class ListingRate
{
    private const int MinimumSupport = 3;
    private const decimal MinimumSupportShare = 0.1m;
    private const decimal HighestPlausibleRate = 0.1m;
    private const decimal ClusterWidth = 1.2m;
    private const decimal LowestListingShare = 0.5m;
    private const decimal HighestListingShare = 1.5m;
    private const decimal FormulaTolerance = 0.02m;
    private const decimal FormulaToleranceIsk = 1m;
    private const decimal HighestPriceChangeShare = 0.6m;

    public static decimal? Reference(IReadOnlyCollection<decimal> rates)
    {
        ArgumentNullException.ThrowIfNull(rates);

        var plausible = rates.Where(rate => rate > 0m && rate <= HighestPlausibleRate).ToList();
        var support = Math.Max(Math.Min(MinimumSupport, plausible.Count), (int)Math.Ceiling(plausible.Count * MinimumSupportShare));

        // Sorted once, the neighbours of a rate are one range found by binary search: a year of listings stays fast.
        var sorted = plausible.Order().ToArray();

        for (var index = sorted.Length - 1; index >= 0; index--)
        {
            var rate = sorted[index];

            if (CountBetween(sorted, rate / ClusterWidth, rate * ClusterWidth) >= support)
            {
                return rate;
            }
        }

        return null;
    }

    private static int CountBetween(decimal[] sorted, decimal lowest, decimal highest)
    {
        return FirstAbove(sorted, highest) - FirstAtLeast(sorted, lowest);
    }

    private static int FirstAtLeast(decimal[] sorted, decimal value)
    {
        var low = 0;
        var high = sorted.Length;

        while (low < high)
        {
            var middle = (low + high) / 2;

            if (sorted[middle] < value)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low;
    }

    private static int FirstAbove(decimal[] sorted, decimal value)
    {
        var low = 0;
        var high = sorted.Length;

        while (low < high)
        {
            var middle = (low + high) / 2;

            if (sorted[middle] <= value)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low;
    }

    /// <summary>
    /// Compares a booked broker fee with the listing fee the formula expects: a match is a listing, a fee well
    /// below is a price change, a fee above stays undecided (null), as skills only ever lower the fee.
    /// </summary>
    public static bool? ByFormula(decimal brokerFee, decimal expectedListingFee)
    {
        if (Math.Abs(brokerFee - expectedListingFee) <= Math.Max(FormulaToleranceIsk, expectedListingFee * FormulaTolerance))
        {
            return true;
        }

        return brokerFee < expectedListingFee * HighestPriceChangeShare ? false : null;
    }

    public static bool IsListing(decimal rate, decimal? reference)
    {
        return reference is { } full && rate >= full * LowestListingShare && rate <= full * HighestListingShare;
    }
}
