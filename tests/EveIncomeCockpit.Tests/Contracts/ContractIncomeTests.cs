using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Provenance;

using static EveIncomeCockpit.Tests.Contracts.ContractSamples;
using static EveIncomeCockpit.Tests.Wallet.Journal;

namespace EveIncomeCockpit.Tests.Contracts;

public sealed class ContractIncomeTests
{
    private const long ContractId = 20;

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
            new ItemFacts(TypeOf, typeId => typeId == 1230 ? 1m : 2m, (_, _) => null), ContractId);

        Assert.Equal([new IncomeShare(IncomeCategory.Mining, 33.33m), new IncomeShare(IncomeCategory.Loot, 66.67m)], split.Shares);
        Assert.False(split.ByQuantity);
        Assert.Equal([new ContractLineAmount(1230, 1, 33.33m), new ContractLineAmount(3001, 1, 66.67m)], split.Lines);
    }

    [Fact]
    public void Without_every_price_the_split_uses_quantities_and_says_so()
    {
        var split = ContractIncomeSplit.Split(10m, [Offered(1230, 3, record: 1), Offered(3001, 1, record: 2)], ItemFacts.TypesOnly(TypeOf), ContractId);

        Assert.Equal(10m, split.Shares.Sum(share => share.Amount));
        Assert.Equal(7.50m, split.Shares[0].Amount);
        Assert.True(split.ByQuantity);
    }

    [Fact]
    public void Items_of_unknown_type_stay_unassigned()
    {
        var split = ContractIncomeSplit.Split(10m, [Offered(424242, 1)], ItemFacts.TypesOnly(TypeOf), ContractId);

        Assert.Equal([new IncomeShare(null, 10m)], split.Shares);
    }

    // 10 ore for 100 ISK: 4 bought at 6 each, 3 opening stock, 1 dropped, 2 mined without a receipt.
    [Fact]
    public void A_sold_line_counts_by_the_origin_of_its_units_and_purchases_only_with_their_profit()
    {
        var cover = new DisposalCover(
            new Disposal("contract:20:1", 1230, 10, Issued),
            [
                new LotUse("b", LotOrigin.MarketPurchase, 4, 6m),
                new LotUse("o", LotOrigin.OpeningStock, 3, null),
                new LotUse("d", LotOrigin.Drop, 1, 0m),
            ],
            2);
        var facts = new ItemFacts(TypeOf, _ => null, (_, _) => cover);

        var split = ContractIncomeSplit.Split(100m, [Offered(1230, 10)], facts, ContractId);

        Assert.Equal(
            [
                new IncomeShare(IncomeCategory.OpeningStockSale, 30m),
                new IncomeShare(IncomeCategory.Loot, 10m),
                new IncomeShare(IncomeCategory.Mining, 20m),
                new IncomeShare(IncomeCategory.TradeProfit, 40m - 24m),
            ],
            split.Shares);
    }

    [Fact]
    public void Purchased_units_without_a_unit_price_stay_unassigned()
    {
        var cover = new DisposalCover(new Disposal("contract:20:1", 1230, 2, Issued), [new LotUse("c", LotOrigin.ContractPurchase, 2, null)], 0);

        var split = ContractIncomeSplit.Split(10m, [Offered(1230, 2)], new ItemFacts(TypeOf, _ => null, (_, _) => cover), ContractId);

        Assert.Equal([new IncomeShare(null, 10m)], split.Shares);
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
