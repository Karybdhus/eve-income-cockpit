using EveIncomeCockpit.App.Contracts;
using EveIncomeCockpit.App.Trading;
using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Ratting;
using EveIncomeCockpit.Core.Trading;

namespace EveIncomeCockpit.App.Ratting;

/// <summary>
/// Loot sold in a period, counted as on the income page: on the market the dropped units and units of loot types sold
/// without a receipt, after their share of tax and fees; by contract the loot part of the receipt. Whoever sold it,
/// it is ratting income; opening stock never is, even of loot types. A contract payment the user assigned counts as
/// assigned, as on the income page.
/// </summary>
internal static class RattingLoot
{
    public static IEnumerable<RattingIncome> Of(
        TradingLedger trading, ContractLedger contracts, IReadOnlyDictionary<int, ItemType> types, ReportingPeriod period, IReadOnlyDictionary<(long CharacterId, long RefId), ManualAssignment> decided)
    {
        var market = trading.Sales
            .Where(sale => period.Contains(sale.Sale.Date))
            .Select(sale => new RattingIncome(sale.Sale.Date, RattingIncomeKind.Loot, MarketLoot(sale, types)));
        var byContract = contracts.Views
            .Where(view => view.Payment?.Entry is { } entry && period.Contains(entry.Date))
            .Where(view => !decided.ContainsKey((view.Payment!.Entry!.OwnerCharacterId, view.Payment.Entry.Id)))
            .Where(view => contracts.IncomeByContract.ContainsKey(view.Contract.ContractId))
            .Select(view => new RattingIncome(view.Payment!.Entry!.Date, RattingIncomeKind.Loot, ContractLoot(contracts.IncomeByContract[view.Contract.ContractId])));

        var usedInStore = trading.StoreLootOf(period).Select(loot => new RattingIncome(loot.At, RattingIncomeKind.Loot, loot.Value));

        return market.Concat(byContract).Concat(usedInStore).Where(income => income.Amount != 0m);
    }

    private static decimal MarketLoot(TradeResult sale, IReadOnlyDictionary<int, ItemType> types)
    {
        var isLootType = ContractIncomeCategories.Of(types.GetValueOrDefault(sale.Sale.TypeId)) == IncomeCategory.Loot;

        return (sale.DropProceeds ?? 0m) + (isLootType ? sale.ProductionProceeds ?? 0m : 0m);
    }

    private static decimal ContractLoot(ContractIncome income)
    {
        return income.Shares.Where(share => share.Category == IncomeCategory.Loot).Sum(share => share.Amount);
    }
}
