using EveIncomeCockpit.Core.Provenance;

namespace EveIncomeCockpit.Core.Trading;

/// <summary>
/// Splits a sale by the origin of its units, so a figure never mixes bought units with free ones: a single bought
/// unit among a hundred of opening stock keeps its own markup (user, 2026-12-17). Revenue and fees go to each origin
/// by its units; the last part takes what rounding leaves, so the parts add up to the sale.
/// </summary>
public static class SaleParts
{
    public static IReadOnlyList<SalePart> Of(TradeResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        var fees = (result.Tax ?? 0m) + result.ListingFee;
        var feesKnown = result.Tax is not null;

        if (result.Cover is not { } cover)
        {
            return [new SalePart(SaleKind.UnknownBasis, result.Sale.Quantity, result.Revenue, fees, null, feesKnown)];
        }

        var groups = Groups(cover)
            .Select(group => result.IsResale && group.Kind == SaleKind.Trade ? group with { Kind = SaleKind.Resale } : group)
            .ToList();
        var parts = new List<SalePart>();
        var revenueLeft = result.Revenue;
        var feesLeft = fees;

        foreach (var (kind, quantity, cost) in groups)
        {
            var isLast = parts.Count == groups.Count - 1;
            var revenue = isLast ? revenueLeft : result.Sale.UnitPrice * quantity;
            var feeShare = isLast ? feesLeft : ShareOf(fees, quantity, result.Sale.Quantity);
            revenueLeft -= revenue;
            feesLeft -= feeShare;
            parts.Add(new SalePart(kind, quantity, revenue, feeShare, cost, feesKnown));
        }

        return parts;
    }

    private static decimal ShareOf(decimal amount, long units, long total)
    {
        return total == 0 ? 0m : amount * units / total;
    }

    // Opening stock and free units cost 0, purchases and production their price; any unknown price leaves the cost unknown.
    private static List<(SaleKind Kind, long Quantity, decimal? Cost)> Groups(DisposalCover cover)
    {
        var groups = cover.Uses
            .GroupBy(use => KindOf(use.Origin))
            .Select(group => (Kind: group.Key, Quantity: group.Sum(use => use.Quantity), Cost: CostOf(group.Key, group.ToList())))
            .ToList();

        if (cover.Uncovered > 0)
        {
            var production = groups.FindIndex(group => group.Kind == SaleKind.OwnProduction);

            if (production >= 0)
            {
                groups[production] = (SaleKind.OwnProduction, groups[production].Quantity + cover.Uncovered, 0m);
            }
            else
            {
                groups.Add((SaleKind.OwnProduction, cover.Uncovered, 0m));
            }
        }

        return groups;
    }

    private static decimal? CostOf(SaleKind kind, List<LotUse> uses)
    {
        if (kind is SaleKind.OpeningStock or SaleKind.Drop or SaleKind.OwnProduction)
        {
            return 0m;
        }

        return uses.All(use => use.UnitCost is not null) ? uses.Sum(use => use.Cost!.Value) : null;
    }

    private static SaleKind KindOf(LotOrigin origin)
    {
        return origin switch
        {
            LotOrigin.MarketPurchase or LotOrigin.ContractPurchase => SaleKind.Trade,
            LotOrigin.OpeningStock => SaleKind.OpeningStock,
            LotOrigin.Drop => SaleKind.Drop,
            LotOrigin.Industry => SaleKind.Industry,
            LotOrigin.LoyaltyStore => SaleKind.LoyaltyStore,
            _ => SaleKind.OwnProduction,
        };
    }
}
