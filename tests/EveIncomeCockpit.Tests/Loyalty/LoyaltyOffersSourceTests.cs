using System.Net;
using System.Net.Http.Headers;

using EveIncomeCockpit.Core.Loyalty;
using EveIncomeCockpit.Infrastructure.Buyback;
using EveIncomeCockpit.Infrastructure.Loyalty;
using EveIncomeCockpit.Infrastructure.Sync;
using EveIncomeCockpit.Tests.Esi;

namespace EveIncomeCockpit.Tests.Loyalty;

public sealed class LoyaltyOffersSourceTests : IDisposable
{
    private const string Character = "90000001";
    private const long WithStore = 1000100;
    private const long WithoutStore = 1000200;

    private const string Offers = """
        [{"offer_id":7,"type_id":501,"quantity":1,"lp_cost":20000,"isk_cost":5000000,"required_items":[{"type_id":601,"quantity":2}]},
         {"offer_id":8,"type_id":502,"quantity":5000,"lp_cost":4000,"isk_cost":0,"ak_cost":10}]
        """;

    private readonly EsiFixture _esi = new();
    private readonly LoyaltyStore _balances;
    private readonly LoyaltyOfferStore _offers;
    private readonly PublicNameStore _names;
    private readonly SyncSourceContext _context;

    public LoyaltyOffersSourceTests()
    {
        _balances = new LoyaltyStore(_esi.DatabasePath);
        _offers = new LoyaltyOfferStore(_esi.DatabasePath);
        _names = new PublicNameStore(_esi.DatabasePath);
        _context = new SyncSourceContext(Character, _esi.Client, _esi.Pages);
        _balances.Save(Character, _esi.Clock.GetUtcNow(), new Dictionary<long, long> { [WithStore] = 100, [WithoutStore] = 50 });
    }

    // A store's offers are kept with their required items; a corporation without a store is remembered as an empty set.
    [Fact]
    public async Task Offers_and_names_of_every_corporation_with_points_are_stored()
    {
        Reply(Offers);
        _esi.Server.Reply(() => EsiFixture.Json("""{"error":"Loyalty store not found"}""", HttpStatusCode.NotFound));
        Reply("""{"name":"Store Corp"}""");
        Reply("""{"name":"Other Corp"}""");

        await Source().RunAsync(_context, TestContext.Current.CancellationToken);

        var catalog = _offers.Catalog();
        var offers = catalog.Newest(WithStore)!.Offers;
        Assert.Equal(new LoyaltyOffer(WithStore, 7, 501, 1, 20_000, 5_000_000m, [new OfferItem(601, 2)]), offers[0], OfferComparer.Instance);
        Assert.Equal((502, 0m), (offers[1].TypeId, offers[1].IskCost));
        Assert.Empty(catalog.Newest(WithoutStore)!.Offers);
        Assert.Equal("Store Corp", _names.All()[WithStore]);
        Assert.Equal([501, 502, 601], _offers.ItemTypes().Order());
    }

    // The same offers again add no set; a corporation without a store is not asked again within the week.
    [Fact]
    public async Task Unchanged_offers_add_no_set_and_a_missing_store_is_not_asked_again_soon()
    {
        Reply(Offers);
        _esi.Server.Reply(() => EsiFixture.Json("""{"error":"Loyalty store not found"}""", HttpStatusCode.NotFound));
        Reply("""{"name":"Store Corp"}""");
        Reply("""{"name":"Other Corp"}""");
        await Source().RunAsync(_context, TestContext.Current.CancellationToken);

        _esi.Clock.Advance(TimeSpan.FromDays(2));
        Reply(Offers);
        await Source().RunAsync(_context, TestContext.Current.CancellationToken);

        Assert.Single(_offers.Catalog().Sets(WithStore));
        Assert.Equal(5, _esi.Server.Requests.Count);
    }

    public void Dispose()
    {
        _esi.Dispose();
    }

    private LoyaltyOffersSource Source()
    {
        return new LoyaltyOffersSource(_balances, _offers, _names, _esi.Clock);
    }

    private void Reply(string body)
    {
        _esi.Server.Reply(() =>
        {
            var response = EsiFixture.Json(body);
            response.Headers.CacheControl = new CacheControlHeaderValue { MaxAge = TimeSpan.FromHours(1) };

            return response;
        });
    }

    // Records compare their lists by reference; offers are equal when their deal is.
    private sealed class OfferComparer : IEqualityComparer<LoyaltyOffer>
    {
        public static OfferComparer Instance { get; } = new();

        public bool Equals(LoyaltyOffer? x, LoyaltyOffer? y)
        {
            return x is not null && y is not null && x.OfferId == y.OfferId && x.SameDealAs(y);
        }

        public int GetHashCode(LoyaltyOffer obj)
        {
            return obj.OfferId.GetHashCode();
        }
    }
}
