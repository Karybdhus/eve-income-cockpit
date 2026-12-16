using EveIncomeCockpit.App;
using EveIncomeCockpit.App.Trading;
using EveIncomeCockpit.App.ViewModels.Trading;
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

    private static TradeItemRow Row(SaleKind kind, decimal? cost)
    {
        return new TradeItemRow("Item", kind, 2, 1_000m, cost, -30m, 470m, ProfitIsPartial: false);
    }
}
