namespace EveIncomeCockpit.Core.Loyalty;

/// <summary>
/// How many units of an item type one character's assets gained after one moment up to another, as its asset scans
/// show it; 0 without scans on both sides.
/// </summary>
public delegate long ItemRise(long characterId, int typeId, DateTimeOffset after, DateTimeOffset until);

/// <summary>
/// Finds loyalty point store purchases. A purchase with ISK has an <c>lp_store</c> journal entry: its amount must be a
/// whole multiple of an offer's ISK cost in a store the character holds points with. A purchase without ISK leaves only
/// the item and a points drop: the drop no other purchase explains must be an exact multiple of the offer's points and
/// the item must have arrived. When several offers fit, the item that arrived decides, then a points drop around the
/// payment that equals exactly one deal's points; still not one deal means not matched, never a guess.
/// </summary>
public static class StorePurchaseDetection
{
    public static StoreDetection Find(IReadOnlyList<StorePayment> payments, IReadOnlyList<LoyaltySnapshot> snapshots, OfferCatalog catalog, ItemRise rise)
    {
        ArgumentNullException.ThrowIfNull(payments);
        ArgumentNullException.ThrowIfNull(snapshots);
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(rise);

        var snapshotsOf = snapshots
            .GroupBy(snapshot => snapshot.CharacterId)
            .ToDictionary(group => group.Key, group => group.OrderBy(snapshot => snapshot.At).ToList());
        var purchases = new List<StorePurchase>();
        var unmatched = new List<StorePayment>();

        foreach (var payment in payments.OrderBy(payment => payment.At))
        {
            var own = snapshotsOf.GetValueOrDefault(payment.CharacterId) ?? [];

            if (Paid(payment, own, catalog, rise) is { } purchase)
            {
                purchases.Add(purchase);
            }
            else
            {
                unmatched.Add(payment);
            }
        }

        purchases.AddRange(WithoutIsk(snapshots, purchases, catalog, rise));

        return new StoreDetection(purchases.OrderBy(purchase => purchase.At).ToList(), unmatched);
    }

    private static StorePurchase? Paid(StorePayment payment, List<LoyaltySnapshot> snapshots, OfferCatalog catalog, ItemRise rise)
    {
        var isk = -payment.Amount;

        if (isk <= 0m)
        {
            return null;
        }

        var fitting = snapshots
            .SelectMany(snapshot => snapshot.PointsByCorporation.Keys)
            .Distinct()
            .SelectMany(corporationId => catalog.At(corporationId, payment.At))
            .Where(offer => offer.IskCost > 0m && isk % offer.IskCost == 0m)
            .Select(offer => (Offer: offer, Count: (long)(isk / offer.IskCost)))
            .ToList();
        var arrived = fitting.Where(candidate => rise(payment.CharacterId, candidate.Offer.TypeId, payment.At, payment.At) >= candidate.Offer.Quantity * candidate.Count).ToList();
        var chosen = Decide(fitting, arrived.Contains) ?? Decide(arrived, candidate => PointsDropAround(snapshots, candidate.Offer.CorporationId, payment.At) == candidate.Offer.LpCost * candidate.Count);

        return chosen is { } deal ? new StorePurchase(payment.CharacterId, payment.At, deal.Offer, deal.Count, payment.RefId) : null;
    }

    // The drop between the last read before and the first read after a moment; null without reads on both sides.
    private static long? PointsDropAround(List<LoyaltySnapshot> snapshots, long corporationId, DateTimeOffset at)
    {
        var before = snapshots.LastOrDefault(snapshot => snapshot.At <= at);
        var after = snapshots.FirstOrDefault(snapshot => snapshot.At > at);

        return before is null || after is null ? null : before.PointsOf(corporationId) - after.PointsOf(corporationId);
    }

    private static IEnumerable<StorePurchase> WithoutIsk(IReadOnlyList<LoyaltySnapshot> snapshots, IReadOnlyList<StorePurchase> paid, OfferCatalog catalog, ItemRise rise)
    {
        foreach (var character in snapshots.GroupBy(snapshot => snapshot.CharacterId))
        {
            var ordered = character.OrderBy(snapshot => snapshot.At).ToList();

            for (var index = 1; index < ordered.Count; index++)
            {
                foreach (var purchase in WithoutIskBetween(ordered[index - 1], ordered[index], paid, catalog, rise))
                {
                    yield return purchase;
                }
            }
        }
    }

    // Only the drop no paid purchase explains, and only an exact multiple of one free offer whose item arrived.
    private static IEnumerable<StorePurchase> WithoutIskBetween(LoyaltySnapshot before, LoyaltySnapshot after, IReadOnlyList<StorePurchase> paid, OfferCatalog catalog, ItemRise rise)
    {
        foreach (var corporationId in before.PointsByCorporation.Keys.Union(after.PointsByCorporation.Keys))
        {
            var spent = LoyaltyInflow.SpentBetween(paid, after.CharacterId, corporationId, before.At, after.At);
            var drop = before.PointsOf(corporationId) - after.PointsOf(corporationId) - spent;

            if (drop <= 0)
            {
                continue;
            }

            var fitting = catalog.At(corporationId, after.At)
                .Where(offer => offer.IskCost == 0m && offer.LpCost > 0 && drop % offer.LpCost == 0)
                .Select(offer => (Offer: offer, Count: drop / offer.LpCost))
                .Where(candidate => rise(after.CharacterId, candidate.Offer.TypeId, before.At, after.At) >= candidate.Offer.Quantity * candidate.Count)
                .ToList();

            if (Decide(fitting, _ => true) is { } chosen)
            {
                yield return new StorePurchase(after.CharacterId, after.At, chosen.Offer, chosen.Count, null);
            }
        }
    }

    // One deal (or several identical ones) wins; otherwise the arrived item narrows it down; anything else stays open.
    private static (LoyaltyOffer Offer, long Count)? Decide(List<(LoyaltyOffer Offer, long Count)> fitting, Func<(LoyaltyOffer Offer, long Count), bool> arrived)
    {
        if (IsOneDeal(fitting))
        {
            return fitting[0];
        }

        var confirmed = fitting.Where(arrived).ToList();

        return IsOneDeal(confirmed) ? confirmed[0] : null;
    }

    private static bool IsOneDeal(List<(LoyaltyOffer Offer, long Count)> fitting)
    {
        return fitting.Count > 0 && fitting.TrueForAll(candidate => candidate.Count == fitting[0].Count && candidate.Offer.SameDealAs(fitting[0].Offer));
    }
}

/// <summary>The detected purchases and the store payments no offer explains unambiguously.</summary>
public sealed record StoreDetection(IReadOnlyList<StorePurchase> Purchases, IReadOnlyList<StorePayment> Unmatched)
{
    public static StoreDetection None { get; } = new([], []);
}
