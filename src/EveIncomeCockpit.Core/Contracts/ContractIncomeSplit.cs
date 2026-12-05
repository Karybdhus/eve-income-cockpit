using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.Core.Contracts;

/// <summary>
/// Splits one contract receipt over the income categories of its items. A type an own character bought (market or
/// contract) before the contract is trade, whose margin is unknown here, so that part stays unassigned.
/// A single category gets the whole amount. Mixed contracts are weighted by item values when every line has
/// a price, otherwise by quantity (visibly estimated). The parts add up to the receipt to the cent.
/// </summary>
public static class ContractIncomeSplit
{
    public static ContractIncome Split(decimal receipt, IReadOnlyList<ContractItem> items, ItemFacts facts, DateTimeOffset contractIssued)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(facts);

        var lines = items.Where(item => item.IsIncluded)
            .Select(item => (Category: CategoryOf(item, facts, contractIssued), Item: item))
            .ToList();
        var categories = lines.Select(line => line.Category).Distinct().ToList();

        if (categories.Count <= 1)
        {
            return new ContractIncome([new IncomeShare(categories.FirstOrDefault(), receipt)], ByQuantity: false);
        }

        var byValue = lines.TrueForAll(line => facts.UnitPriceOf(line.Item.TypeId) is > 0m);
        var weights = lines
            .GroupBy(line => line.Category)
            .Select(group => (group.Key, Weight: group.Sum(line => Weight(line.Item, byValue, facts))))
            .ToList();

        return new ContractIncome(Distribute(receipt, weights), ByQuantity: !byValue);
    }

    private static IncomeCategory? CategoryOf(ContractItem item, ItemFacts facts, DateTimeOffset contractIssued)
    {
        var boughtBefore = facts.FirstPurchaseOf(item.TypeId) is { } bought && bought < contractIssued;

        return boughtBefore ? null : ContractIncomeCategories.Of(facts.TypeOf(item.TypeId));
    }

    private static decimal Weight(ContractItem item, bool byValue, ItemFacts facts)
    {
        return byValue ? item.Quantity * facts.UnitPriceOf(item.TypeId)!.Value : item.Quantity;
    }

    private static List<IncomeShare> Distribute(decimal receipt, List<(IncomeCategory? Category, decimal Weight)> weights)
    {
        var totalWeight = weights.Sum(entry => entry.Weight);
        var totalCents = decimal.Round(receipt * 100m, MidpointRounding.ToZero);
        var exact = weights.Select(entry => totalCents * entry.Weight / totalWeight).ToList();
        var cents = exact.Select(decimal.Floor).ToArray();
        var left = totalCents - cents.Sum();
        var byRemainder = exact.Select((value, index) => (Remainder: value - decimal.Floor(value), Index: index))
            .OrderByDescending(entry => entry.Remainder)
            .ThenBy(entry => entry.Index)
            .ToList();

        for (var position = 0; position < left; position++)
        {
            cents[byRemainder[position].Index] += 1m;
        }

        return weights.Select((entry, index) => new IncomeShare(entry.Category, cents[index] / 100m)).ToList();
    }
}
