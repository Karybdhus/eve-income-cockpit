using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Core.Trading;

namespace EveIncomeCockpit.Core.Income;

/// <summary>
/// The income category a market sale is listed under: where its goods came from, the same split that fills the
/// categories. A sale of mixed origin goes to the origin that brought most of its revenue; one of unknown origin is trading.
/// </summary>
public static class MarketSaleCategory
{
    public static IncomeCategory? Of(TradeResult sale, ItemType? type)
    {
        ArgumentNullException.ThrowIfNull(sale);

        return SaleParts.Of(sale).MaxBy(part => part.Revenue)?.Kind switch
        {
            SaleKind.OpeningStock => IncomeCategory.OpeningStockSale,
            SaleKind.Drop => IncomeCategory.Loot,
            SaleKind.Industry => IncomeCategory.Industry,
            SaleKind.LoyaltyStore => IncomeCategory.LoyaltyStore,
            SaleKind.Resale => IncomeCategory.Resale,
            SaleKind.OwnProduction => ContractIncomeCategories.Of(type),
            _ => IncomeCategory.TradeProfit,
        };
    }
}
