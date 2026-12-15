namespace EveIncomeCockpit.Core.Loyalty;

/// <summary>
/// The stored offer lists of the loyalty point stores, one per fetch that changed something. A purchase is matched
/// against the list valid at its time: the newest fetched before it, or the oldest one when the store was first read
/// after the purchase.
/// </summary>
public sealed class OfferCatalog(IReadOnlyList<OfferSet> sets)
{
    public static OfferCatalog Empty { get; } = new([]);

    public IReadOnlyList<long> Corporations => sets.Select(set => set.CorporationId).Distinct().ToList();

    public IReadOnlyList<OfferSet> Sets(long corporationId)
    {
        return sets.Where(set => set.CorporationId == corporationId).ToList();
    }

    /// <summary>The newest stored set of a corporation, or null before its store was first read.</summary>
    public OfferSet? Newest(long corporationId)
    {
        return sets.Where(set => set.CorporationId == corporationId).MaxBy(set => set.FetchedAt);
    }

    public IReadOnlyList<LoyaltyOffer> At(long corporationId, DateTimeOffset at)
    {
        var ofCorporation = sets.Where(set => set.CorporationId == corporationId).OrderBy(set => set.FetchedAt).ToList();

        if (ofCorporation.Count == 0)
        {
            return [];
        }

        return (ofCorporation.LastOrDefault(set => set.FetchedAt <= at) ?? ofCorporation[0]).Offers;
    }
}

/// <summary>The offers of one store as fetched at one moment.</summary>
public sealed record OfferSet(long CorporationId, DateTimeOffset FetchedAt, IReadOnlyList<LoyaltyOffer> Offers);
