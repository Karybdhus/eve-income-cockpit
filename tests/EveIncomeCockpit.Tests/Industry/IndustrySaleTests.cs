using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Provenance;
using EveIncomeCockpit.Core.Trading;
using EveIncomeCockpit.Core.Wallet;

using static EveIncomeCockpit.Tests.Contracts.ContractSamples;

namespace EveIncomeCockpit.Tests.Industry;

/// <summary>
/// Sales of industry output: the receipt after tax and fees minus the output's cost is industry profit, never trading.
/// </summary>
public sealed class IndustrySaleTests
{
    private static readonly DateTimeOffset Day = new(2026, 12, 4, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void A_market_sale_of_output_earns_industry_profit_and_no_trade_profit()
    {
        var sale = new WalletTransaction(2, 1, Day, 165, 4, 1_000m, Stranger, EveIds.StationJita44, IsBuy: false, IsPersonal: true, 20);
        var cover = new DisposalCover(new Disposal("tx:2", 165, 4, Day), [new LotUse("job:7", LotOrigin.Industry, 4, 400m)], 0);

        var result = new TradeResult(sale, cover, Tax: -80m);

        Assert.Equal(SaleKind.Industry, result.Kind);
        Assert.Equal(3_920m - 1_600m, result.IndustryProfit);
        Assert.Equal(0m, result.TradeProfit);
    }

    [Fact]
    public void Output_of_unknown_cost_leaves_the_sale_profit_unknown()
    {
        var sale = new WalletTransaction(2, 1, Day, 165, 4, 1_000m, Stranger, EveIds.StationJita44, IsBuy: false, IsPersonal: true, 20);
        var cover = new DisposalCover(new Disposal("tx:2", 165, 4, Day), [new LotUse("job:7", LotOrigin.Industry, 4, null)], 0);

        var result = new TradeResult(sale, cover, Tax: -80m);

        Assert.Equal(SaleKind.UnknownBasis, result.Kind);
        Assert.Null(result.IndustryProfit);
    }

    [Fact]
    public void A_contract_sale_of_output_counts_as_industry_after_its_cost()
    {
        var cover = new DisposalCover(new Disposal("contract:20:1", 165, 10, Day), [new LotUse("job:7", LotOrigin.Industry, 10, 4m)], 0);

        var split = ContractIncomeSplit.Split(100m, [Offered(165, 10)], new ItemFacts(_ => null, _ => null, (_, _) => cover), 20);

        Assert.Equal([new IncomeShare(IncomeCategory.Industry, 60m)], split.Shares);
    }
}
