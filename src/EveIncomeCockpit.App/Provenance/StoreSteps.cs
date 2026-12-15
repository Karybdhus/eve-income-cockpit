using System.Globalization;

using EveIncomeCockpit.Core.Loyalty;
using EveIncomeCockpit.Core.Provenance;

namespace EveIncomeCockpit.App.Provenance;

/// <summary>
/// The detected loyalty point store purchases and what they add to FIFO: one lot of the store item per purchase in
/// the buyer's pool, like a market purchase, and the required items it consumed from the buyer's pool.
/// </summary>
public sealed record StoreSteps(StoreDetection Detection, IReadOnlyList<Acquisition> Lots, IReadOnlyList<Disposal> Consumption)
{
    public static StoreSteps None { get; } = new(StoreDetection.None, [], []);

    public static StoreSteps Of(StoreDetection detection, LotPools pools, IReadOnlyDictionary<int, decimal> dropUnitValues)
    {
        ArgumentNullException.ThrowIfNull(detection);
        ArgumentNullException.ThrowIfNull(pools);
        ArgumentNullException.ThrowIfNull(dropUnitValues);

        var consumption = detection.Purchases.SelectMany(purchase => InputsOf(purchase, pools)).ToList();
        var lots = detection.Purchases.Select(purchase => LotOf(purchase, pools, dropUnitValues)).ToList();

        return new StoreSteps(detection, lots, consumption);
    }

    /// <summary>The disposal id of one required item of a purchase.</summary>
    public static string InputId(StorePurchase purchase, int typeId)
    {
        ArgumentNullException.ThrowIfNull(purchase);

        return purchase.Id + ":" + typeId.ToString(CultureInfo.InvariantCulture);
    }

    private static IEnumerable<Disposal> InputsOf(StorePurchase purchase, LotPools pools)
    {
        return purchase.RequiredItems.Select(item => new Disposal(InputId(purchase, item.TypeId), item.TypeId, item.Quantity, purchase.At)
        {
            Pool = pools.Of(purchase.CharacterId),
            Seller = purchase.CharacterId,
        });
    }

    private static Acquisition LotOf(StorePurchase purchase, LotPools pools, IReadOnlyDictionary<int, decimal> dropUnitValues)
    {
        var inputs = purchase.RequiredItems.Select(item => InputId(purchase, item.TypeId)).ToList();

        return new Acquisition(purchase.Id, purchase.Offer.TypeId, purchase.Units, null, purchase.At, LotOrigin.LoyaltyStore)
        {
            Pool = pools.Of(purchase.CharacterId),
            Production = new ProductionCost(inputs, purchase.IskPaid) { DropUnitValues = dropUnitValues },
        };
    }
}
