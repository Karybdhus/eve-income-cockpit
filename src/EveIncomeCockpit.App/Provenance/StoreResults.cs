using EveIncomeCockpit.Core.Loyalty;
using EveIncomeCockpit.Core.Provenance;

namespace EveIncomeCockpit.App.Provenance;

/// <summary>
/// The detected store purchases with what they cost: the store's ISK and the recipe items as FIFO priced them, and
/// the value of dropped recipe items, which counts as loot income on the purchase day. A recipe cost is null while an
/// item's cost or a drop's value is not known.
/// </summary>
public sealed record StoreResults(IReadOnlyList<StorePurchaseResult> Purchases, IReadOnlyList<StorePayment> UnmatchedPayments)
{
    public static StoreResults None { get; } = new([], []);

    public static StoreResults Of(StoreSteps steps, IReadOnlyDictionary<string, DisposalCover> coverById)
    {
        ArgumentNullException.ThrowIfNull(steps);
        ArgumentNullException.ThrowIfNull(coverById);

        var lots = steps.Lots.ToDictionary(lot => lot.SourceId, StringComparer.Ordinal);
        var results = steps.Detection.Purchases
            .Select(purchase => ResultOf(purchase, lots[purchase.Id].Production!, coverById))
            .ToList();

        return new StoreResults(results, steps.Detection.Unmatched);
    }

    private static StorePurchaseResult ResultOf(StorePurchase purchase, ProductionCost cost, IReadOnlyDictionary<string, DisposalCover> coverById)
    {
        var covers = cost.InputIds.Select(id => coverById.GetValueOrDefault(id)).ToList();
        var dropped = covers.Aggregate((decimal?)0m, (sum, cover) => cover is null ? sum : sum + cost.DropCost(cover));
        var recipe = cost.Total(coverById) - purchase.IskPaid;

        return new StorePurchaseResult(purchase, recipe, dropped);
    }
}

/// <summary>One store purchase: its recipe cost (without the store ISK) and the value of its dropped recipe items.</summary>
public sealed record StorePurchaseResult(StorePurchase Purchase, decimal? RecipeCost, decimal? DroppedValue)
{
    /// <summary>Store ISK plus recipe cost; null while the recipe cost is not known.</summary>
    public decimal? Cost => RecipeCost + Purchase.IskPaid;
}
