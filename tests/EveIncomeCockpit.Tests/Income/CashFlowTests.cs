using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Wallet;

using static EveIncomeCockpit.Tests.Wallet.Journal;

namespace EveIncomeCockpit.Tests.Income;

public sealed class CashFlowTests
{
    [Theory]
    [InlineData("market_transaction", 100, CashFlowGroup.MarketSales)]
    [InlineData("market_transaction", -100, CashFlowGroup.Purchases)]
    [InlineData("bounty_prizes", 100, CashFlowGroup.Ratting)]
    [InlineData("bounty_prize_corporation_tax", -10, CashFlowGroup.Taxes)]
    [InlineData("insurance", 100, CashFlowGroup.Rewards)]
    [InlineData("insurance", -100, CashFlowGroup.OtherExpenses)]
    [InlineData("brokers_fee", -5, CashFlowGroup.Fees)]
    [InlineData("planetary_export_tax", -5, CashFlowGroup.PlanetaryIndustry)]
    [InlineData("skill_purchase", -5, CashFlowGroup.Skills)]
    [InlineData("contract_price", -5, CashFlowGroup.Purchases)]
    [InlineData("contract_reward_deposited", -5, CashFlowGroup.CourierRewards)]
    [InlineData("contract_collateral", -5, CashFlowGroup.Neutral)]
    [InlineData("player_donation", -5, CashFlowGroup.Donations)]
    [InlineData("player_donation", 5, CashFlowGroup.Unresolved)]
    [InlineData("repair_bill", -5, CashFlowGroup.OtherExpenses)]
    [InlineData("player_trading", 0, CashFlowGroup.Neutral)]
    public void An_entry_goes_to_the_group_of_its_type_and_sign(string refType, int amount, CashFlowGroup expected)
    {
        Assert.Equal(expected, GroupOf(Entry(refType, amount)));
    }

    // ESI logs the escrow of a buy order, never its later fill: placed money is spent, returned money is not income.
    [Fact]
    public void Returned_buy_order_money_lowers_the_purchases()
    {
        var flow = SummaryOf(Entry("market_escrow", -1_000m), Entry("market_escrow", 300m));

        Assert.Equal(-700m, flow.Groups[CashFlowGroup.Purchases]);
        Assert.Equal(0m, flow.Income);
    }

    [Fact]
    public void Money_between_own_characters_is_neither_income_nor_expense()
    {
        Assert.Equal(CashFlowGroup.Neutral, GroupOf(Entry("player_donation", -50m, firstParty: 1, secondParty: 2)));
        Assert.Equal(
            CashFlowGroup.Neutral,
            CashFlow.GroupOf(Entry("player_trading", 50m), Classify(Entry("player_trading", 50m)), isBetweenOwnCharacters: true));
    }

    // ESI names the owner of a buy order as both parties; that is still a purchase.
    [Fact]
    public void A_buy_order_with_its_owner_on_both_sides_is_a_purchase()
    {
        var order = Entry("market_escrow", -50m, firstParty: 1, secondParty: 1);

        Assert.Equal(CashFlowGroup.Purchases, CashFlow.GroupOf(order, Classify(order), isBetweenOwnCharacters: true));
    }

    [Fact]
    public void The_users_decision_wins()
    {
        var gift = Entry("player_donation", 50m);

        Assert.Equal(CashFlowGroup.Neutral, CashFlow.GroupOf(gift, Classify(gift), ManualAssignment.NotIncome(AssignmentKind.LoanReceived)));
        Assert.Equal(CashFlowGroup.OtherIncome, CashFlow.GroupOf(gift, Classify(gift), ManualAssignment.AsIncome(IncomeCategory.Service)));
        Assert.Equal(CashFlowGroup.Ratting, CashFlow.GroupOf(gift, Classify(gift), ManualAssignment.EscalationSale()));
    }

    [Fact]
    public void Every_side_together_is_the_balance_of_all_payments()
    {
        var flow = SummaryOf(
            Entry("market_transaction", 1_000m),
            Entry("transaction_tax", -80m),
            Entry("market_escrow", -400m),
            Entry("player_donation", 70m),
            Entry("contract_collateral", -200m));

        Assert.Equal(1_000m, flow.Income);
        Assert.Equal(-480m, flow.Expenses);
        Assert.Equal(70m, flow.Unresolved);
        Assert.Equal(-200m, flow.Neutral);
        Assert.Equal(390m, flow.Balance);
        Assert.Equal(flow.Balance, flow.Income + flow.Expenses + flow.Unresolved + flow.Neutral);
    }

    private static JournalClassification Classify(JournalEntry entry)
    {
        return JournalClassifier.Classify(entry, Own);
    }

    private static CashFlowGroup GroupOf(JournalEntry entry)
    {
        return CashFlow.GroupOf(entry, Classify(entry));
    }

    private static CashFlowSummary SummaryOf(params JournalEntry[] entries)
    {
        return CashFlowSummary.Of(entries.Select(entry => (GroupOf(entry), entry.Amount ?? 0m)));
    }
}
