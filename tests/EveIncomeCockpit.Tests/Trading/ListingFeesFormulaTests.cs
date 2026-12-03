using EveIncomeCockpit.Core.Trading;
using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.Tests.Trading;

/// <summary>
/// With a known fee basis the broker fee formula (1.5 % here) decides at NPC stations. Each order is worth
/// 1,000,000 and sells completely; its listing fee would be 15,000 broker fee (plus SCC).
/// </summary>
public sealed class ListingFeesFormulaTests
{
    private const long Station = 60003760;
    private static readonly DateTimeOffset Start = new(2026, 11, 20, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void A_fee_matching_the_formula_is_a_listing_with_its_scc_surcharge()
    {
        var split = Split([(1, -15_000m), (1, -5_000m)]);

        Assert.Equal(-20_000m, split.ByTransaction[(1, 1)]);
    }

    [Fact]
    public void Fees_well_below_the_formula_are_price_changes_even_when_all_orders_share_that_rate()
    {
        var split = Split([(1, -3_900m), (2, -3_900m), (3, -3_900m)]);

        Assert.Empty(split.ByTransaction);
        Assert.Equal(-11_700m, split.Running.Sum(fee => fee.Amount));
    }

    [Fact]
    public void A_fee_above_the_formula_from_before_skills_rose_falls_back_to_the_observed_rate()
    {
        var split = Split([(1, -20_000m)]);

        Assert.Equal(-20_000m, split.ByTransaction[(1, 1)]);
    }

    private static ListingFeeSplit Split((int Order, decimal Amount)[] fees)
    {
        var orders = Enumerable.Range(1, 3).Select(id => new PlacedOrder(1, id, Start.AddHours(id), 34, Station, false, 10_000m, 100)).ToList();
        var journal = fees.Select((fee, index) => new JournalEntry(
            index + 1, 1, Start.AddHours(fee.Order), index > 0 && fees[index - 1].Order == fee.Order ? "market_provider_tax" : "brokers_fee",
            fee.Amount, null, null, null, null, null, "fee", null, null, null)).ToList();
        var transactions = orders.Select(order => new WalletTransaction(order.OrderId, 1, order.Issued.AddMinutes(5), 34, 100, 10_000m, 99, Station, false, true, 100 + order.OrderId)).ToList();

        return ListingFees.Split(journal, orders, OrderFills.Match(orders, transactions), transactions, _ => 0.015m);
    }
}
