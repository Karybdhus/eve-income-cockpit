using EveIncomeCockpit.Core.Contracts;

using static EveIncomeCockpit.Tests.Wallet.Journal;

namespace EveIncomeCockpit.Tests.Contracts;

public sealed class ContractPaymentTests
{
    [Fact]
    public void One_receipt_naming_the_contract_proves_the_payment()
    {
        var payments = ContractPayment.Match([Entry("contract_price_payment_corp", 900m, contextId: 10, contextIdType: "contract_id")], Own);

        Assert.True(payments[10].IsPaid);
    }

    [Fact]
    public void Two_receipts_for_one_contract_are_a_conflict_and_prove_nothing()
    {
        var payments = ContractPayment.Match(
        [
            Entry("contract_price", 900m, id: 1, contextId: 10, contextIdType: "contract_id"),
            Entry("contract_price", 900m, id: 2, contextId: 10, contextIdType: "contract_id"),
        ], Own);

        Assert.True(payments[10].IsConflict);
        Assert.False(payments[10].IsPaid);
    }

    [Fact]
    public void Payments_without_contract_context_or_of_strangers_prove_nothing()
    {
        var payments = ContractPayment.Match(
        [
            Entry("contract_price", 900m, id: 1),
            Entry("player_donation", 900m, id: 2, contextId: 10, contextIdType: "contract_id"),
            Entry("contract_price", 900m, id: 3, owner: 77, contextId: 11, contextIdType: "contract_id"),
            Entry("contract_price", -900m, id: 4, contextId: 12, contextIdType: "contract_id"),
        ], Own);

        Assert.Empty(payments);
    }
}
