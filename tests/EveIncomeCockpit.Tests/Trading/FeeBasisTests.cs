using EveIncomeCockpit.Core.Trading;

namespace EveIncomeCockpit.Tests.Trading;

public sealed class FeeBasisTests
{
    private const long CaldariNavy = 1000035;
    private const long CaldariState = 500001;

    private static readonly StationOwner Jita = new(60003760, CaldariNavy, CaldariState);

    [Fact]
    public void The_npc_broker_rate_falls_with_broker_relations_and_raw_faction_and_corporation_standings()
    {
        var basis = new FeeBasis(5, 4, 5, new Dictionary<long, decimal> { [CaldariState] = 2m, [CaldariNavy] = 3m });

        Assert.Equal(0.0138m, basis.NpcBrokerRate(Jita));
    }

    [Fact]
    public void Standings_missing_from_the_snapshot_are_neutral()
    {
        var basis = new FeeBasis(3, 0, 0, new Dictionary<long, decimal>());

        Assert.Equal(0.021m, basis.NpcBrokerRate(Jita));
        Assert.Equal(0.021m, basis.NpcBrokerRate(Jita with { FactionId = null }));
    }

    [Fact]
    public void Sales_tax_and_relist_discount_follow_accounting_and_advanced_broker_relations()
    {
        var basis = new FeeBasis(0, 4, 5, new Dictionary<long, decimal>());

        Assert.Equal(0.03375m, basis.SalesTaxRate);
        Assert.Equal(0.74m, basis.RelistDiscount);
    }

    [Fact]
    public void A_price_change_pays_the_discounted_fee_on_the_new_value_plus_the_full_fee_on_the_increase()
    {
        // The worked examples of the EVE University trading guide (1.88 %, Advanced Broker Relations IV).
        Assert.Equal(530.16m, MarketFees.Relist(0.0188m, 0.74m, 70_000m, 60_000m));
        Assert.Equal(244.40m, MarketFees.Relist(0.0188m, 0.74m, 50_000m, 60_000m));
    }

    [Fact]
    public void Every_fee_is_at_least_100_isk()
    {
        Assert.Equal(100m, MarketFees.Listing(0.0138m, 1_000m));
        Assert.Equal(100m, MarketFees.Relist(0.0138m, 0.74m, 1_000m, 1_000m));
        Assert.Equal(1_380m, MarketFees.Listing(0.0138m, 100_000m));
    }
}
