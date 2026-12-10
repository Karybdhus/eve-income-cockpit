using EveIncomeCockpit.Core.Assets;

namespace EveIncomeCockpit.Tests.Assets;

public sealed class BlueprintOffersTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void The_lowest_single_original_offer_prices_each_research_level()
    {
        PublicContract[] contracts = [Sale(1, 900m), Sale(2, 700m), Sale(3, 400m)];
        PublicContractItem[] items = [Original(1, 10, 20), Original(2, 10, 20), Original(3, 8, 16)];

        var lowest = BlueprintOffers.Lowest(contracts, items, Now);

        Assert.Equal(700m, lowest[new BlueprintResearch(681, 10, 20)]);
        Assert.Equal(400m, lowest[new BlueprintResearch(681, 8, 16)]);
        Assert.Equal(2, lowest.Count);
    }

    // A bundle has no price per item, a copy is no original, and only open sales ask a price.
    [Fact]
    public void Bundles_copies_auctions_expired_and_wanted_items_do_not_count()
    {
        PublicContract[] contracts =
        [
            Sale(1, 100m),
            Sale(2, 100m),
            new(3, IsItemExchange: false, 100m, Now.AddDays(1)),
            new(4, IsItemExchange: true, 100m, Now.AddDays(-1)),
            Sale(5, 100m),
            Sale(6, 0m),
        ];
        PublicContractItem[] items =
        [
            Original(1, 10, 20), new(1, 34, 1, true, false, null, null),
            Original(2, 10, 20) with { IsBlueprintCopy = true },
            Original(3, 10, 20),
            Original(4, 10, 20),
            Original(5, 10, 20) with { IsIncluded = false },
            Original(6, 10, 20),
        ];

        Assert.Empty(BlueprintOffers.Lowest(contracts, items, Now));
    }

    private static PublicContract Sale(long id, decimal price)
    {
        return new PublicContract(id, IsItemExchange: true, price, Now.AddDays(10));
    }

    private static PublicContractItem Original(long contractId, int me, int te)
    {
        return new PublicContractItem(contractId, 681, 1, IsIncluded: true, IsBlueprintCopy: false, me, te);
    }
}
