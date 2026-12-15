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
        var row = Row(SaleKind.Mixed, averageCost: null) with { NothingAcquired = true };

        Assert.Equal(UiText.NotBought, new TradeItemRowViewModel(row).AverageCost);
    }

    [Fact]
    public void An_unknown_price_paid_stays_unknown_and_a_known_one_is_shown()
    {
        Assert.Equal(UiText.NotFetched, new TradeItemRowViewModel(Row(SaleKind.Trade, averageCost: null)).AverageCost);
        Assert.Equal(UiText.Isk(250m), new TradeItemRowViewModel(Row(SaleKind.Industry, averageCost: 250m)).AverageCost);
    }

    private static TradeItemRow Row(SaleKind kind, decimal? averageCost)
    {
        return new TradeItemRow("Item", kind, 2, 1_000m, averageCost, -30m, 470m, ProfitIsPartial: false);
    }
}
