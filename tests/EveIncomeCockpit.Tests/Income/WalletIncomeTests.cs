using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Wallet;

using static EveIncomeCockpit.Tests.Wallet.Journal;

namespace EveIncomeCockpit.Tests.Income;

public sealed class WalletIncomeTests
{
    [Fact]
    public void Without_any_entry_every_category_is_unknown_not_zero()
    {
        var summary = WalletIncome.Summarize([]);

        Assert.Empty(summary.Known);
        Assert.Equal(Enum.GetValues<IncomeCategory>().Length, summary.Unknown.Count());
    }

    [Fact]
    public void Ratting_is_bounty_plus_ess_minus_the_booked_tax_once()
    {
        var summary = Summarize(
            Entry("bounty_prizes", 1_000_000m, id: 1),
            Entry("bounty_prize_corporation_tax", -100_000m, id: 2),
            Entry("ess_escrow_transfer", 250_000.55m, id: 3, contextId: 30000142, contextIdType: "system_id"));

        Assert.Equal(1_150_000.55m, summary.Known[IncomeCategory.Ratting]);
    }

    [Fact]
    public void Market_sales_and_internal_transfers_are_not_income()
    {
        var summary = Summarize(
            Entry("market_transaction", 5_000_000m, id: 1),
            Entry("player_donation", 2_000_000m, id: 2, firstParty: 2, secondParty: 1));

        Assert.Equal(0m, summary.KnownTotal);
        Assert.False(summary.IsKnown(IncomeCategory.TradeProfit));
        Assert.Equal(0m, summary.Unassigned);
    }

    [Fact]
    public void Money_without_evidence_is_unassigned_never_misc()
    {
        var summary = Summarize(
            Entry("player_donation", 3_000_000m, id: 1, firstParty: 99, secondParty: 1),
            Entry("something_new_from_ccp", 1_000m, id: 2));

        Assert.Equal(3_001_000m, summary.Unassigned);
        Assert.Equal(0m, summary.Known[IncomeCategory.Misc]);
    }

    [Fact]
    public void Unassigned_money_is_grouped_by_journal_type_largest_first()
    {
        var groups = WalletIncome.UnassignedByType(Shares(
            Entry("contract_price", 5_000m, id: 1, firstParty: 99, secondParty: 1),
            Entry("contract_price", 7_000m, id: 2, firstParty: 99, secondParty: 1),
            Entry("player_donation", 3_000m, id: 3, firstParty: 99, secondParty: 1),
            Entry("bounty_prizes", 1_000m, id: 4)));

        Assert.Equal([new UnassignedGroup("contract_price", 2, 12_000m), new UnassignedGroup("player_donation", 1, 3_000m)], groups);
    }

    [Fact]
    public void Measured_fees_and_taxes_are_summed_once()
    {
        var fees = WalletCosts.FeesAndTaxes(Classify(
            Entry("brokers_fee", -100m, id: 1),
            Entry("transaction_tax", -50m, id: 2),
            Entry("brokers_fee", 20m, id: 3),
            Entry("bounty_prize_corporation_tax", -500m, id: 4)));

        Assert.Equal(-150m, fees);
    }

    [Fact]
    public void Categories_other_modules_provide_stay_unknown()
    {
        var summary = Summarize(Entry("bounty_prizes", 10m));

        Assert.False(summary.IsKnown(IncomeCategory.Mining));
        Assert.False(summary.IsKnown(IncomeCategory.PlanetaryIndustry));
    }

    private static IncomeSummary Summarize(params JournalEntry[] entries)
    {
        return WalletIncome.Summarize(Shares(entries));
    }

    private static List<(JournalEntry, IReadOnlyList<IncomeShare>)> Shares(params JournalEntry[] entries)
    {
        return Classify(entries).ConvertAll(item => (item.Item1, WalletIncome.SharesOf(item.Item1, item.Item2)));
    }

    private static List<(JournalEntry, JournalClassification)> Classify(params JournalEntry[] entries)
    {
        return entries.Select(entry => (entry, JournalClassifier.Classify(entry, Own))).ToList();
    }
}
