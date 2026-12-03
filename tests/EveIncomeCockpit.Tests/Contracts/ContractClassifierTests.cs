using EveIncomeCockpit.Core.Contracts;

using static EveIncomeCockpit.Tests.Contracts.ContractSamples;
using static EveIncomeCockpit.Tests.Wallet.Journal;

namespace EveIncomeCockpit.Tests.Contracts;

public sealed class ContractClassifierTests
{
    [Fact]
    public void Items_offered_to_the_own_corporation_are_a_buyback()
    {
        Assert.Equal(ContractPurpose.Buyback, ContractClassifier.Classify(ItemExchange(), [Offered(1230, 100)], Own));
    }

    [Fact]
    public void Items_offered_to_a_stranger_are_a_sale_and_bought_items_a_purchase()
    {
        Assert.Equal(ContractPurpose.Sale, ContractClassifier.Classify(ItemExchange(assignee: Stranger), [Offered(1230, 1)], Own));
        Assert.Equal(ContractPurpose.Purchase, ContractClassifier.Classify(ItemExchange(issuer: Stranger, acceptor: 1), [Offered(1230, 1)], Own));
    }

    [Fact]
    public void A_contract_between_own_characters_is_internal_even_with_a_price()
    {
        Assert.Equal(ContractPurpose.Internal, ContractClassifier.Classify(ItemExchange(assignee: 2), [Offered(1230, 1)], Own));
    }

    [Fact]
    public void Direction_comes_from_the_items_never_from_the_price()
    {
        Assert.Equal(ContractPurpose.Other, ContractClassifier.Classify(ItemExchange(), items: null, Own));
        Assert.Equal(ContractPurpose.Other, ContractClassifier.Classify(ItemExchange(), [Offered(1230, 1), Asked(34, 5)], Own));
    }

    [Fact]
    public void A_courier_job_is_never_a_buyback()
    {
        Assert.Equal(ContractPurpose.Courier, ContractClassifier.Classify(Courier(issuer: 1, acceptor: Stranger), null, Own));
    }
}
