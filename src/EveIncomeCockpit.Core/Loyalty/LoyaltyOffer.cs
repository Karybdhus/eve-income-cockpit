namespace EveIncomeCockpit.Core.Loyalty;

/// <summary>
/// One offer of a corporation's loyalty point store as ESI lists it: per purchase it gives <see cref="Quantity"/> units
/// of <see cref="TypeId"/> for the loyalty points, the ISK and the required items.
/// </summary>
public sealed record LoyaltyOffer(long CorporationId, long OfferId, int TypeId, long Quantity, long LpCost, decimal IskCost, IReadOnlyList<OfferItem> RequiredItems)
{
    /// <summary>Two offers that cost and give exactly the same are interchangeable for matching.</summary>
    public bool SameDealAs(LoyaltyOffer other)
    {
        ArgumentNullException.ThrowIfNull(other);

        return CorporationId == other.CorporationId && TypeId == other.TypeId && Quantity == other.Quantity && LpCost == other.LpCost
            && IskCost == other.IskCost && RequiredItems.OrderBy(item => item.TypeId).SequenceEqual(other.RequiredItems.OrderBy(item => item.TypeId));
    }
}

/// <summary>An item a store offer requires, per single purchase.</summary>
public sealed record OfferItem(int TypeId, long Quantity);
