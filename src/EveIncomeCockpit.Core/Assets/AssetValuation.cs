using EveIncomeCockpit.Core.Money;

namespace EveIncomeCockpit.Core.Assets;

/// <summary>
/// Values a set of assets with a price book. Every stack is quantity times unit price, kept exact; the sum
/// is rounded to cents once at the end. The category slices are cent-exact shares of that rounded total.
/// Blueprints are counted, never valued: copies have no market price, and originals carry their NPC value in the
/// blueprint library only (user, 2026-12-10).
/// </summary>
public static class AssetValuation
{
    private const int BlueprintCategory = 9;

    public static AssetValue Value(IEnumerable<AssetItem> items, PriceBook prices, Func<int, ItemType?> typeOf)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(prices);
        ArgumentNullException.ThrowIfNull(typeOf);

        var exactByCategory = new Dictionary<WealthCategory, decimal>();
        var exactFallback = 0m;
        var priced = 0;
        var unpriced = 0;
        var blueprints = 0;

        foreach (var item in items)
        {
            if (IsBlueprint(item, typeOf(item.TypeId)))
            {
                blueprints++;
                continue;
            }

            if (StackValue(item, prices) is not { } stack)
            {
                unpriced++;
                continue;
            }

            priced++;
            var category = WealthCategories.Of(typeOf(item.TypeId));
            exactByCategory[category] = exactByCategory.GetValueOrDefault(category) + stack.Exact;
            exactFallback += stack.Source == PriceSource.CcpAverage ? stack.Exact : 0m;
        }

        var total = RoundToCents(exactByCategory.Values.Sum());

        return new AssetValue(total, RoundToCents(exactFallback), SplitByCategory(total, exactByCategory), priced, unpriced, blueprints);
    }

    /// <summary>The exact value of one stack, or null without a price (blueprint copies never have one).</summary>
    public static (decimal Exact, PriceSource Source)? StackValue(AssetItem item, PriceBook prices)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(prices);

        if (item.IsBlueprintCopy || item.Quantity <= 0 || prices.Find(item.TypeId) is not { } price)
        {
            return null;
        }

        return (item.Quantity * price.Price, price.Source);
    }

    /// <summary>Whether the item is a blueprint, original or copy, which the wealth never includes.</summary>
    public static bool IsBlueprint(AssetItem item, ItemType? type)
    {
        ArgumentNullException.ThrowIfNull(item);

        return item.IsBlueprintCopy || IsBlueprint(type);
    }

    public static bool IsBlueprint(ItemType? type)
    {
        return type?.CategoryId == BlueprintCategory;
    }

    public static decimal RoundToCents(decimal exact)
    {
        return decimal.Round(exact, 2, MidpointRounding.AwayFromZero);
    }

    private static Dictionary<WealthCategory, decimal> SplitByCategory(decimal total, Dictionary<WealthCategory, decimal> exact)
    {
        var categories = exact.Keys.Order().ToList();

        if (total <= 0m || categories.Count == 0)
        {
            return categories.ToDictionary(category => category, _ => 0m);
        }

        var shares = LargestRemainderAllocation.Allocate(total, categories.Select(category => exact[category]).ToList());

        return categories.Zip(shares).ToDictionary(pair => pair.First, pair => pair.Second);
    }
}
