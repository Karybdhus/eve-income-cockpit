using EveIncomeCockpit.App.Contracts;
using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Colonies;
using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Core.Provenance;

namespace EveIncomeCockpit.App.Provenance;

/// <summary>
/// Prices the planetary goods taken out of the purchase lots. A market buy and a single-type contract know their unit
/// cost; a mixed contract's price is split over its items by today's value, and stays unknown when an item has no price.
/// </summary>
public static class PlanetaryPurchases
{
    public static IReadOnlyList<PlanetaryPurchase> Of(IReadOnlyList<Acquisition> planetary, IReadOnlyList<ContractView> views, PriceBook prices)
    {
        ArgumentNullException.ThrowIfNull(planetary);
        ArgumentNullException.ThrowIfNull(prices);

        var contractOf = ContractGoods.Purchases(views)
            .SelectMany(view => ContractGoods.Offered(view).Select(item => (Id: ContractGoods.SaleId(view.Contract.ContractId, item), View: view)))
            .ToDictionary(entry => entry.Id, entry => entry.View, StringComparer.Ordinal);

        return planetary
            .Select(lot => new PlanetaryPurchase(lot.TypeId, lot.Quantity, CostOf(lot, contractOf.GetValueOrDefault(lot.SourceId), prices), lot.At))
            .ToList();
    }

    private static decimal? CostOf(Acquisition lot, ContractView? contract, PriceBook prices)
    {
        if (lot.UnitCost is { } unitCost)
        {
            return unitCost * lot.Quantity;
        }

        if (contract?.Contract.Price is not { } price)
        {
            return null;
        }

        var values = ContractGoods.Offered(contract).Select(item => prices.Find(item.TypeId)?.Price * item.Quantity).ToList();
        var own = prices.Find(lot.TypeId)?.Price * lot.Quantity;

        return values.TrueForAll(value => value is > 0m) && own is { } mine ? price * mine / values.Sum(value => value!.Value) : null;
    }
}
