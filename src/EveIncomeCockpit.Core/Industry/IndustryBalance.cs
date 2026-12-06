using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Provenance;
using EveIncomeCockpit.Core.Trading;
using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.Core.Industry;

/// <summary>
/// The industry result of one period. Profit is what sold output earned after tax, fees and production cost, on the
/// market and by contract, minus running industry fees (research, copying, invention, cancelled jobs) and materials lost in cancelled jobs. Fees of production jobs paid in
/// the period are shown, but already sit in their output's cost. Sales whose output cost is unknown are counted apart.
/// </summary>
public sealed record IndustryBalance(
    decimal MarketProfit,
    decimal ContractProfit,
    decimal Revenue,
    decimal ProductionFees,
    decimal RunningFees,
    int SalesWithUnknownCost,
    IReadOnlyList<ProductResult> Products)
{
    /// <summary>Cost of materials lost in jobs cancelled during the period, negative.</summary>
    public decimal CancelledMaterials { get; init; }

    /// <summary>Jobs cancelled during the period whose lost materials have no known cost.</summary>
    public int CancelledWithUnknownCost { get; init; }

    public decimal Profit => MarketProfit + ContractProfit + RunningFees + CancelledMaterials;

    public bool HasActivity => Revenue != 0m || ProductionFees != 0m || RunningFees != 0m || ContractProfit != 0m || SalesWithUnknownCost > 0
        || CancelledMaterials != 0m || CancelledWithUnknownCost > 0;

    public static IndustryBalance Of(
        IEnumerable<TradeResult> sales,
        IEnumerable<IncomeShare> contractShares,
        IReadOnlyList<(JournalEntry Entry, JournalClassification Classification)> journal,
        IReadOnlySet<long> productionJobIds,
        CancelledJobLoss cancelled,
        ReportingPeriod period)
    {
        ArgumentNullException.ThrowIfNull(sales);
        ArgumentNullException.ThrowIfNull(contractShares);
        ArgumentNullException.ThrowIfNull(journal);
        ArgumentNullException.ThrowIfNull(period);
        ArgumentNullException.ThrowIfNull(cancelled);

        var output = sales.Where(sale => period.Contains(sale.Sale.Date) && sale.Cover?.QuantityFrom(LotOrigin.Industry) > 0).ToList();
        var known = output.Where(sale => sale.IndustryProfit is not null).ToList();
        var fees = journal.Where(item => item.Classification.Category == JournalCategory.IndustryFee).ToList();
        var running = IndustryRunningCosts.Of(fees, productionJobIds);

        return new IndustryBalance(
            known.Sum(sale => sale.IndustryProfit!.Value),
            contractShares.Where(share => share.Category == IncomeCategory.Industry).Sum(share => share.Amount),
            output.Sum(IndustryRevenue),
            fees.Sum(item => item.Entry.Amount ?? 0m) - running,
            running,
            output.Count - known.Count,
            ProductsOf(known))
        {
            CancelledMaterials = cancelled.Amount,
            CancelledWithUnknownCost = cancelled.Unknown,
        };
    }

    private static decimal IndustryRevenue(TradeResult sale)
    {
        return sale.Revenue * sale.Cover!.QuantityFrom(LotOrigin.Industry) / sale.Sale.Quantity;
    }

    private static List<ProductResult> ProductsOf(List<TradeResult> sales)
    {
        return sales
            .GroupBy(sale => sale.Sale.TypeId)
            .Select(group => new ProductResult(
                group.Key,
                group.Sum(sale => sale.Cover!.QuantityFrom(LotOrigin.Industry)),
                group.Sum(IndustryRevenue),
                group.Sum(sale => sale.Cover!.CostFrom(LotOrigin.Industry)!.Value),
                group.Sum(sale => sale.IndustryProfit!.Value)))
            .OrderByDescending(product => product.Profit)
            .ToList();
    }
}

/// <summary>What one product earned on the market in the period: units, revenue, production cost and profit.</summary>
public sealed record ProductResult(int TypeId, long Units, decimal Revenue, decimal Cost, decimal Profit);
