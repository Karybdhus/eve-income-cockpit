using EveIncomeCockpit.App.Contracts;
using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Colonies;
using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Core.Provenance;

namespace EveIncomeCockpit.App.Provenance;

/// <summary>
/// Prices the bought planetary goods no industry job used: the used units are material cost of their jobs. A market buy and a single-type contract know their unit
/// cost; a mixed contract's price is split over its items by today's value, and stays unknown when an item has no price.
/// </summary>
public static class PlanetaryPurchases
{
    public static IReadOnlyList<PlanetaryPurchase> Of(
        IReadOnlyList<Acquisition> planetary, IReadOnlyDictionary<string, long> usedByJobs, IReadOnlyList<ContractView> views, PriceBook prices)
    {
        ArgumentNullException.ThrowIfNull(planetary);
        ArgumentNullException.ThrowIfNull(usedByJobs);
        ArgumentNullException.ThrowIfNull(prices);

        var contractOf = ContractGoods.Purchases(views)
            .SelectMany(view => ContractGoods.Offered(view).Select(item => (Id: ContractGoods.SaleId(view.Contract.ContractId, item), View: view)))
            .ToDictionary(entry => entry.Id, entry => entry.View, StringComparer.Ordinal);

        return planetary
            .Select(lot => (Lot: lot, Left: lot.Quantity - Math.Min(lot.Quantity, usedByJobs.GetValueOrDefault(lot.SourceId))))
            .Where(entry => entry.Left > 0)
            .Select(entry => new PlanetaryPurchase(
                entry.Lot.TypeId, entry.Left, CostOf(entry.Lot, contractOf.GetValueOrDefault(entry.Lot.SourceId), prices) * entry.Left / entry.Lot.Quantity, entry.Lot.At))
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
