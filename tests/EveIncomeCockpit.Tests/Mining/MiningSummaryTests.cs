using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Mining;
using EveIncomeCockpit.Core.Provenance;
using EveIncomeCockpit.Core.Trading;
using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.Tests.Mining;

/// <summary>
/// Alpha mined 1000 Veldspar (price 10) on 1 Dec and 500 more on 2 Dec; Beta mined 200 of an ore without a price on 2 Dec.
/// </summary>
public sealed class MiningSummaryTests
{
    private const long Alpha = 1;
    private const long Beta = 2;
    private const int Veldspar = 1230;
    private const int Unpriced = 9999;

    private static readonly MiningEntry[] Entries =
    [
        new(Alpha, new DateOnly(2026, 12, 1), 30000142, Veldspar, 1000),
        new(Alpha, new DateOnly(2026, 12, 2), 30000142, Veldspar, 500),
        new(Beta, new DateOnly(2026, 12, 2), 30000144, Unpriced, 200),
    ];

    [Fact]
    public void Mined_ore_is_summed_by_day_type_and_character_and_a_missing_price_stays_unknown()
    {
        var period = new ReportingPeriod(new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(2026, 12, 3, 0, 0, 0, TimeSpan.Zero));

        var summary = MiningSummary.Of(Entries, period, typeId => typeId == Veldspar ? 10m : null);

        Assert.Equal(1700, summary.Units);
        Assert.Equal(15_000m, summary.EstimatedValue);
        Assert.Equal(200, summary.UnitsWithoutPrice);
        Assert.Equal([10_000m, 5_000m], summary.Days.Select(day => day.EstimatedValue));
        Assert.Equal(new MinedAmount(Veldspar, 1500, 15_000m), summary.ByType[0]);
        Assert.Null(summary.ByType[1].Value);
        Assert.Equal(2, summary.CharacterCount);
    }

    // Mined ore cost nothing and is proven own production: its sale is income by item type, never trading.
    [Fact]
    public void A_sale_of_mined_ore_is_own_production()
    {
        var lot = Assert.Single(MiningLots.Of([Entries[0]], new LotPools(new HashSet<long>())));
        var sale = new WalletTransaction(1, Alpha, lot.At.AddHours(5), Veldspar, 1000, 12m, 900, 60003760, IsBuy: false, IsPersonal: true, 1);
        var cover = new DisposalCover(new Disposal("s", Veldspar, 1000, sale.Date), [new LotUse(lot.SourceId, LotOrigin.Mining, 1000, 0m)], 0);

        var result = new TradeResult(sale, cover, Tax: -100m);

        Assert.Equal(SaleKind.OwnProduction, result.Kind);
        Assert.Equal(11_900m, result.ProductionProceeds);
        Assert.Equal(0m, result.TradeProfit);
        Assert.Equal("character:1", lot.Pool);
    }
}
