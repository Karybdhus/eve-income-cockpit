using System.Globalization;

namespace EveIncomeCockpit.Core.Loyalty;

/// <summary>
/// A detected loyalty point store purchase: <see cref="Count"/> times one offer, by one character at one moment.
/// <see cref="PaymentRefId"/> is the journal entry of its ISK part; offers without ISK have none.
/// </summary>
public sealed record StorePurchase(long CharacterId, DateTimeOffset At, LoyaltyOffer Offer, long Count, long? PaymentRefId)
{
    public long CorporationId => Offer.CorporationId;

    public long LpSpent => Offer.LpCost * Count;

    public decimal IskPaid => Offer.IskCost * Count;

    public long Units => Offer.Quantity * Count;

    public IEnumerable<OfferItem> RequiredItems => Offer.RequiredItems.Select(item => item with { Quantity = item.Quantity * Count });

    /// <summary>The id the purchase's lot and its consumed recipe items share in the provenance ledger.</summary>
    public string Id => string.Create(CultureInfo.InvariantCulture, $"lp:{CharacterId}:{At.ToUnixTimeSeconds()}:{Offer.OfferId}");
}

/// <summary>The ISK part of a store purchase as the wallet journal books it (a negative amount).</summary>
public sealed record StorePayment(long CharacterId, long RefId, DateTimeOffset At, decimal Amount);
