using EveIncomeCockpit.App;
using EveIncomeCockpit.App.Trading;
using EveIncomeCockpit.App.ViewModels.Trading;
using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Trading;

namespace EveIncomeCockpit.Tests.Trading;

public sealed class TradeItemRowViewModelTests
{
    // A mix of drops and opening stock was shown as "unknown" cost although nothing was ever bought (user, 2026-12-12).
    [Fact]
    public void Items_never_bought_or_built_show_no_purchase_whatever_their_mix()
    {
        var row = Row(SaleKind.Mixed, cost: 0m) with { NothingAcquired = true };

        Assert.Equal(UiText.NotBought, new TradeItemRowViewModel(row).Cost);
    }

    [Fact]
    public void An_unknown_price_paid_stays_unknown_and_a_known_one_is_shown()
    {
        Assert.Equal(UiText.NotFetched, new TradeItemRowViewModel(Row(SaleKind.Trade, cost: null)).Cost);
        Assert.Equal(UiText.TableIsk(500m), new TradeItemRowViewModel(Row(SaleKind.Industry, cost: 500m)).Cost);
    }

    // Sale price minus purchase price plus fees must give the profit, so the row reads without guessing (user, 2026-12-15).
    [Fact]
    public void Purchase_price_sale_price_and_fees_add_up_to_the_profit()
    {
        var row = new TradeItemRowViewModel(Row(SaleKind.Trade, cost: 500m));

        Assert.Equal((UiText.TableIsk(500m), UiText.TableIsk(1_000m), UiText.TableIsk(-30m), UiText.TableIsk(470m)), (row.Cost, row.Revenue, row.Fees, row.Profit));
    }

    // Carbon and force cables come from hacking sites; "own production" read as if they were made (user, 2026-12-17).
    [Fact]
    public void Units_without_a_receipt_are_named_by_their_goods_kind_when_they_were_found()
    {
        static string KindOf(IncomeCategory? goods) => new TradeItemRowViewModel(Row(SaleKind.OwnProduction, cost: 0m) with { GoodsKind = goods }).Kind;

        Assert.Equal(UiText.CategoryName(IncomeCategory.Hacking), KindOf(IncomeCategory.Hacking));
        Assert.Equal(UiText.CategoryName(IncomeCategory.Salvage), KindOf(IncomeCategory.Salvage));
        Assert.Equal(UiText.CategoryName(IncomeCategory.Loot), KindOf(IncomeCategory.Loot));
        Assert.Equal(UiText.SaleKindName(SaleKind.OwnProduction), KindOf(IncomeCategory.Mining));
        Assert.Equal(UiText.SaleKindName(SaleKind.OwnProduction), KindOf(IncomeCategory.PlanetaryIndustry));
        Assert.Equal(UiText.SaleKindName(SaleKind.OwnProduction), KindOf(null));
    }

    [Fact]
    public void A_bought_item_keeps_its_origin_whatever_its_goods_kind()
    {
        var row = Row(SaleKind.Trade, cost: 500m) with { GoodsKind = IncomeCategory.Hacking };

        Assert.Equal(UiText.SaleKindName(SaleKind.Trade), new TradeItemRowViewModel(row).Kind);
    }

    // Loot and other found goods earn their whole price after fees; they have no markup (user, 2026-12-17).
    [Fact]
    public void Items_without_a_price_paid_have_no_markup_and_an_unknown_profit_is_not_fetched()
    {
        Assert.Equal(UiText.NoMarkup, new TradeItemRowViewModel(Row(SaleKind.Drop, cost: 0m)).MarkupPercent);
        Assert.Equal(UiText.NotFetched, new TradeItemRowViewModel(Row(SaleKind.UnknownBasis, cost: null) with { Profit = null }).MarkupPercent);
        Assert.Equal(UiText.TablePercent(9m), new TradeItemRowViewModel(Row(SaleKind.Trade, cost: 100m) with { MarkupPercent = 900m }).MarkupPercent);
    }

    private static TradeItemRow Row(SaleKind kind, decimal? cost)
    {
        return new TradeItemRow("Item", kind, 2, 1_000m, cost, -30m, 470m, ProfitIsPartial: false);
    }
}
