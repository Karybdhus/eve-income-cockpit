using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Provenance;

namespace EveIncomeCockpit.Core.Contracts;

/// <summary>
/// Splits one contract receipt over its lines and each line over the origin of its units, like a market sale:
/// purchased units are trade profit (their share minus their cost; an unknown cost leaves the share unassigned),
/// opening stock is its own category, drops are loot and own production counts by item type. Without an origin
/// picture a line counts by its item type. Lines are weighted by item values when every line has a price,
/// otherwise by quantity (visibly estimated). Apart from the deducted costs the parts add up to the receipt to the cent.
/// </summary>
public static class ContractIncomeSplit
{
    public static ContractIncome Split(decimal receipt, IReadOnlyList<ContractItem> items, ItemFacts facts, long contractId)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(facts);

        var lines = items.Where(item => item.IsIncluded).ToList();

        if (lines.Count == 0)
        {
            return new ContractIncome([new IncomeShare(null, receipt)], ByQuantity: false);
        }

        var byValue = lines.TrueForAll(line => facts.UnitPriceOf(line.TypeId) is > 0m);
        var lineAmounts = Distribute(receipt, lines.Select(line => Weight(line, byValue, facts)).ToList());
        var shares = lines
            .SelectMany((line, index) => SharesOf(line, lineAmounts[index], facts, facts.CoverOf(contractId, line)))
            .GroupBy(share => share.Category)
            .Select(group => new IncomeShare(group.Key, group.Sum(share => share.Amount)))
            .ToList();

        return new ContractIncome(shares, ByQuantity: !byValue && shares.Count > 1)
        {
            Lines = lines.Select((line, index) => new ContractLineAmount(line.TypeId, line.Quantity, lineAmounts[index])).ToList(),
        };
    }

    private static IEnumerable<IncomeShare> SharesOf(ContractItem line, decimal amount, ItemFacts facts, DisposalCover? cover)
    {
        var byType = ContractIncomeCategories.Of(facts.TypeOf(line.TypeId));

        if (cover is null)
        {
            return [new IncomeShare(byType, amount)];
        }

        var parts = new List<(IncomeCategory? Category, long Quantity, decimal? Cost)>
            {
                (IncomeCategory.OpeningStockSale, cover.QuantityFrom(LotOrigin.OpeningStock), 0m),
                (IncomeCategory.Loot, cover.QuantityFrom(LotOrigin.Drop), 0m),
                (IncomeCategory.Industry, cover.QuantityFrom(LotOrigin.Industry), cover.CostFrom(LotOrigin.Industry)),
                (IncomeCategory.LoyaltyStore, cover.QuantityFrom(LotOrigin.LoyaltyStore), cover.CostFrom(LotOrigin.LoyaltyStore)),
                (byType, cover.Uncovered + cover.QuantityFrom(LotOrigin.Mining), 0m),
                (IncomeCategory.TradeProfit, cover.PurchasedQuantity, PurchaseCost(cover)),
            }
            .Where(part => part.Quantity > 0)
            .ToList();
        var amounts = Distribute(amount, parts.Select(part => (decimal)part.Quantity).ToList());

        return parts.Select((part, index) => part.Cost is { } cost
            ? new IncomeShare(part.Category, amounts[index] - cost)
            : new IncomeShare(null, amounts[index]));
    }

    private static decimal? PurchaseCost(DisposalCover cover)
    {
        return cover.CostFrom(LotOrigin.MarketPurchase) + cover.CostFrom(LotOrigin.ContractPurchase);
    }

    private static decimal Weight(ContractItem item, bool byValue, ItemFacts facts)
    {
        return byValue ? item.Quantity * facts.UnitPriceOf(item.TypeId)!.Value : item.Quantity;
    }

    private static List<decimal> Distribute(decimal amount, List<decimal> weights)
    {
        var totalWeight = weights.Sum();

        if (totalWeight <= 0m)
        {
            return weights.Select((_, index) => index == 0 ? amount : 0m).ToList();
        }

        var totalCents = decimal.Round(amount * 100m, MidpointRounding.ToZero);
        var exact = weights.Select(weight => totalCents * weight / totalWeight).ToList();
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

        return cents.Select(value => value / 100m).ToList();
    }
}
