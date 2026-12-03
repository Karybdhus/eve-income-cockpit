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

    public static decimal? Reference(IReadOnlyCollection<decimal> rates)
    {
        ArgumentNullException.ThrowIfNull(rates);

        var plausible = rates.Where(rate => rate > 0m && rate <= HighestPlausibleRate).ToList();
        var support = Math.Max(Math.Min(MinimumSupport, plausible.Count), (int)Math.Ceiling(plausible.Count * MinimumSupportShare));

        return plausible
            .OrderDescending()
            .Cast<decimal?>()
            .FirstOrDefault(rate => plausible.Count(other => other >= rate / ClusterWidth && other <= rate * ClusterWidth) >= support);
    }

    public static bool IsListing(decimal rate, decimal? reference)
    {
        return reference is { } full && rate >= full * LowestListingShare && rate <= full * HighestListingShare;
    }
}
