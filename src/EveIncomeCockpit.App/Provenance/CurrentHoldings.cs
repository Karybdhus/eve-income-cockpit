using EveIncomeCockpit.Infrastructure.Assets;

namespace EveIncomeCockpit.App.Provenance;

/// <summary>
/// What all characters own today by item type. Items in sell orders are still owned: they left the hangar but
/// are not sold yet. Blueprint copies are no stock: they have no market price.
/// </summary>
public static class CurrentHoldings
{
    public static Dictionary<int, long> Of(AssetModuleStores stores, IEnumerable<string> characterIds)
    {
        ArgumentNullException.ThrowIfNull(stores);
        ArgumentNullException.ThrowIfNull(characterIds);

        var owned = new Dictionary<int, long>();

        foreach (var characterId in characterIds)
        {
            foreach (var item in stores.Assets.CurrentItems(characterId).Where(item => !item.IsBlueprintCopy))
            {
                owned[item.TypeId] = owned.GetValueOrDefault(item.TypeId) + item.Quantity;
            }

            foreach (var order in stores.Orders.Current(characterId)?.Orders.Where(order => !order.IsBuyOrder) ?? [])
            {
                owned[order.TypeId] = owned.GetValueOrDefault(order.TypeId) + order.VolumeRemain;
            }
        }

        return owned;
    }

    /// <summary>ISK held for open buy orders, or null when a buy order's escrow is unknown.</summary>
    public static decimal? BuyEscrow(AssetModuleStores stores, IEnumerable<string> characterIds)
    {
        ArgumentNullException.ThrowIfNull(stores);
        ArgumentNullException.ThrowIfNull(characterIds);

        var buys = characterIds.SelectMany(characterId => stores.Orders.Current(characterId)?.Orders ?? []).Where(order => order.IsBuyOrder).ToList();

        return buys.TrueForAll(order => order.Escrow is not null) ? buys.Sum(order => order.Escrow!.Value) : null;
    }
}
