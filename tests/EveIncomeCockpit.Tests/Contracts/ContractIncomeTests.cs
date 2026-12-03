using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Core.Income;

using static EveIncomeCockpit.Tests.Contracts.ContractSamples;
using static EveIncomeCockpit.Tests.Wallet.Journal;

namespace EveIncomeCockpit.Tests.Contracts;

public sealed class ContractIncomeTests
{
    [Fact]
    public void A_paid_buyback_of_ore_counts_fully_as_mining()
    {
        var income = IncomeOf(ItemExchange(status: ContractStatus.Finished), [Offered(1230, 1000)], 900m);

        Assert.Equal([new IncomeShare(IncomeCategory.Mining, 900m)], income!.Shares);
    }

    [Fact]
    public void A_mixed_buyback_is_split_by_value_to_the_cent()
    {
        var split = ContractIncomeSplit.Split(100m, [Offered(1230, 1, record: 1), Offered(3001, 1, record: 2)],
            new ItemFacts(TypeOf, typeId => typeId == 1230 ? 1m : 2m, _ => null), Issued);

        Assert.Equal([new IncomeShare(IncomeCategory.Mining, 33.33m), new IncomeShare(IncomeCategory.Loot, 66.67m)], split.Shares);
        Assert.False(split.ByQuantity);
    }

    [Fact]
    public void Without_every_price_the_split_uses_quantities_and_says_so()
    {
        var split = ContractIncomeSplit.Split(10m, [Offered(1230, 3, record: 1), Offered(3001, 1, record: 2)], ItemFacts.TypesOnly(TypeOf), Issued);

        Assert.Equal(10m, split.Shares.Sum(share => share.Amount));
        Assert.Equal(7.50m, split.Shares[0].Amount);
        Assert.True(split.ByQuantity);
    }

    [Fact]
    public void Items_of_unknown_type_stay_unassigned()
    {
        var split = ContractIncomeSplit.Split(10m, [Offered(424242, 1)], ItemFacts.TypesOnly(TypeOf), Issued);

        Assert.Equal([new IncomeShare(null, 10m)], split.Shares);
    }

    [Fact]
    public void Items_bought_on_the_market_before_the_contract_are_trade_and_stay_unassigned()
    {
        var facts = new ItemFacts(TypeOf, _ => null, typeId => typeId == 3001 ? Issued.AddDays(-3) : Issued.AddDays(1));

        var split = ContractIncomeSplit.Split(10m, [Offered(3001, 1, record: 1), Offered(1230, 1, record: 2)], facts, Issued);

        Assert.Equal([new IncomeShare(null, 5m), new IncomeShare(IncomeCategory.Mining, 5m)], split.Shares);
    }

    [Fact]
    public void A_delivered_courier_job_counts_as_service_and_an_unpaid_one_not_at_all()
    {
        var paid = IncomeOf(Courier(), null, 5_000_000m, refType: "contract_reward");
        var failed = IncomeOf(Courier(status: ContractStatus.Failed), null, 5_000_000m, refType: "contract_reward");

        Assert.Equal(IncomeCategory.Service, paid!.Shares.Single().Category);
        Assert.Null(failed);
        Assert.Null(IncomeOf(Courier(), null, receipt: null));
    }

    [Fact]
    public void Internal_and_purchase_contracts_never_are_income()
    {
        Assert.Null(IncomeOf(ItemExchange(assignee: 2, status: ContractStatus.Finished), [Offered(1230, 1)], 900m));
        Assert.Null(IncomeOf(ItemExchange(issuer: Stranger, acceptor: 1, status: ContractStatus.Finished), [Offered(1230, 1)], 900m));
    }

    [Fact]
    public void Collateral_and_reward_deposits_are_neither_income_nor_unassigned()
    {
        var entry = Entry("contract_collateral_refund", 100_000_000m, contextId: 20, contextIdType: "contract_id");

        Assert.Empty(WalletIncome.SharesOf(entry, Core.Wallet.JournalClassifier.Classify(entry, Own)));
    }

    private static ContractIncome? IncomeOf(Contract contract, IReadOnlyList<ContractItem>? items, decimal? receipt, string refType = "contract_price_payment_corp")
    {
        var journal = receipt is { } amount ? [Entry(refType, amount, contextId: contract.ContractId, contextIdType: "contract_id")] : Array.Empty<Core.Wallet.JournalEntry>();
        var view = ContractView.Of(contract, items, Own, ContractPayment.Match(journal, Own));

        return ContractIncomeRules.Of(view, Own, ItemFacts.TypesOnly(TypeOf));
    }
}
