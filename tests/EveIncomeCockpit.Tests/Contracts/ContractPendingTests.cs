using EveIncomeCockpit.Core.Contracts;

using static EveIncomeCockpit.Tests.Contracts.ContractSamples;
using static EveIncomeCockpit.Tests.Wallet.Journal;

namespace EveIncomeCockpit.Tests.Contracts;

public sealed class ContractPendingTests
{
    private static readonly DateTimeOffset Now = Issued.AddDays(2);
    private static readonly Dictionary<long, ContractPayment> NoPayments = [];

    [Fact]
    public void Open_sales_and_buybacks_of_own_characters_are_pending_at_their_price()
    {
        var views = new[]
        {
            View(ItemExchange(id: 1, price: 100m)),
            View(ItemExchange(id: 2, price: 50m, assignee: Stranger)),
        };

        Assert.Equal(150m, ContractPending.Total(views, Own, Now));
    }

    [Fact]
    public void Expired_finished_internal_and_paid_contracts_are_not_pending()
    {
        var paid = ContractPayment.Match([Entry("contract_price", 70m, contextId: 4, contextIdType: "contract_id")], Own);
        var views = new[]
        {
            View(ItemExchange(id: 1, expires: Now.AddMinutes(-1))),
            View(ItemExchange(id: 2, status: ContractStatus.Finished)),
            View(ItemExchange(id: 3, assignee: 2)),
            ContractView.Of(ItemExchange(id: 4, price: 70m), [Offered(1230, 1)], Own, paid),
        };

        Assert.Equal(0m, ContractPending.Total(views, Own, Now));
    }

    [Fact]
    public void A_sale_set_by_hand_on_a_contract_without_price_is_not_pending()
    {
        var withoutPrice = ItemExchange(id: 5) with { Price = null };
        var views = new[] { View(withoutPrice) with { Purpose = ContractPurpose.Sale }, View(ItemExchange(id: 6, price: 40m)) };

        Assert.Equal(40m, ContractPending.Total(views, Own, Now));
    }

    private static ContractView View(Contract contract)
    {
        return ContractView.Of(contract, [Offered(1230, 1)], Own, NoPayments);
    }
}
