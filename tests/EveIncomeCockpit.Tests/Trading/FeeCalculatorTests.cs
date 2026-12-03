using EveIncomeCockpit.Core.Trading;

namespace EveIncomeCockpit.Tests.Trading;

/// <summary>100 units at 1,000 ISK (value 100,000), broker 1.5 %, sales tax 3.375 %, relist discount 74 %.</summary>
public sealed class FeeCalculatorTests
{
    private static readonly FeeRates Rates = new(0.015m, 0.03375m, 0.74m);

    [Fact]
    public void A_sell_order_pays_broker_fee_and_sales_tax()
    {
        Assert.Equal(new FeeEstimate(1_500m, 3_375m, 95_125m), FeeCalculator.Estimate(FeeOperation.SellOrder, Rates, 100, 1_000m));
    }

    [Fact]
    public void Selling_into_a_buy_order_pays_only_the_tax()
    {
        Assert.Equal(new FeeEstimate(0m, 3_375m, 96_625m), FeeCalculator.Estimate(FeeOperation.InstantSell, Rates, 100, 1_000m));
    }

    [Fact]
    public void A_buy_order_costs_its_value_plus_the_broker_fee()
    {
        Assert.Equal(new FeeEstimate(1_500m, 0m, -101_500m), FeeCalculator.Estimate(FeeOperation.BuyOrder, Rates, 100, 1_000m));
    }

    [Fact]
    public void A_price_change_costs_the_relist_fee()
    {
        // 26 % of 1.5 % on 110,000 plus 1.5 % on the 10,000 increase.
        Assert.Equal(new FeeEstimate(579m, 0m, -579m), FeeCalculator.Estimate(FeeOperation.PriceChange, Rates, 100, 1_100m, 1_000m));
    }
}
