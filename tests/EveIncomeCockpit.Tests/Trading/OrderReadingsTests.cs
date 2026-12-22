using System.Net.Http.Headers;

using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Trading;
using EveIncomeCockpit.Core.Wallet;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Storage;
using EveIncomeCockpit.Infrastructure.Storage.Migrations;
using EveIncomeCockpit.Infrastructure.Sync;
using EveIncomeCockpit.Infrastructure.Trading;
using EveIncomeCockpit.Tests.Esi;
using EveIncomeCockpit.Tests.Storage;

namespace EveIncomeCockpit.Tests.Trading;

/// <summary>
/// Units left, range and state of the orders: how they are read and stored, and which purchases they rule out.
/// </summary>
public sealed class OrderReadingsTests : IDisposable
{
    private const string Character = "90000001";
    private const long OrderMarket = 1_000_000_000_001;
    private const long OtherStation = 60000002;
    private static readonly DateTimeOffset Placed = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly EsiFixture _esi = new();
    private readonly OrderReadingStore _store;
    private readonly SyncSourceContext _context;

    public OrderReadingsTests()
    {
        _store = new OrderReadingStore(_esi.DatabasePath);
        _context = new SyncSourceContext(Character, _esi.Client, _esi.Pages);
    }

    // ESI built this list 15 minutes ago (5 minutes of its 20 are left), so it says nothing about trades since then.
    [Fact]
    public async Task Open_orders_are_read_with_units_left_and_range_as_of_when_esi_built_the_list()
    {
        Reply("""[{"order_id":5,"type_id":34,"location_id":60003760,"is_buy_order":true,"price":5.5,"volume_remain":7,"volume_total":10,"escrow":55,"range":"5","issued":"2026-12-01T10:00:00Z"}]""", TimeSpan.FromMinutes(5));

        await new MarketOrderSource(new MarketOrderStore(_esi.DatabasePath), _esi.Clock).RunAsync(_context, TestContext.Current.CancellationToken);

        var built = _esi.Clock.GetUtcNow().AddMinutes(-15);
        Assert.Equal([new OrderReading(90000001, 5, MarketOrderState.Open, 7, "5", built, built)], _store.All());
    }

    [Fact]
    public async Task The_history_adds_how_an_order_ended_and_the_units_it_never_traded()
    {
        Reply("""[{"order_id":5,"type_id":34,"location_id":60003760,"is_buy_order":true,"price":5.5,"volume_remain":3,"volume_total":10,"range":"station","state":"cancelled","issued":"2026-12-01T10:00:00Z"}]""", TimeSpan.FromHours(1));

        await new MarketOrderHistorySource(new MarketOrderArchive(_esi.DatabasePath), _store, _esi.Clock).RunAsync(_context, TestContext.Current.CancellationToken);

        var reading = Assert.Single(_store.All());
        Assert.Equal((MarketOrderState.Cancelled, 3L, "station"), (reading.State, reading.UnitsLeft, reading.Range));
    }

    [Fact]
    public void A_reading_without_a_trade_only_moves_its_last_seen_time()
    {
        _store.Save(Character, Placed.AddHours(1), [Listed(10)]);
        _store.Save(Character, Placed.AddHours(2), [Listed(10)]);
        _store.Save(Character, Placed.AddHours(3), [Listed(4)]);

        Assert.Equal(
            [(10L, Placed.AddHours(1), Placed.AddHours(2)), (4L, Placed.AddHours(3), Placed.AddHours(3))],
            _store.All().OrderBy(reading => reading.FirstSeen).Select(reading => (reading.UnitsLeft, reading.FirstSeen, reading.LastSeen)));
    }

    [Fact]
    public void The_migration_takes_over_the_open_orders_already_stored()
    {
        using var database = new TemporaryDatabase();
        new DatabaseMigrator(MigrationCatalog.All.Take(27).ToList(), new DatabaseBackup(new FixedTimeProvider())).Migrate(database.FilePath);
        database.Execute("""
            INSERT INTO market_orders VALUES ('1', 5, 34, 60003760, 1, '5.5', 7, 10, '55', '2026-12-01T10:00:00.000Z');
            INSERT INTO market_order_scans VALUES ('1', '2026-12-01T13:00:00.000Z');
            """);

        new DatabaseMigrator(MigrationCatalog.All, new DatabaseBackup(new FixedTimeProvider())).Migrate(database.FilePath);

        var read = Placed.AddMinutes(40);
        Assert.Equal([new OrderReading(1, 5, MarketOrderState.Open, 7, null, read, read)], new OrderReadingStore(database.FilePath).All());
        Assert.Equal(1L, database.Scalar("SELECT COUNT(*) FROM market_orders;"));
    }

    // Both orders fit by price; the older one had all its units left after the purchase, so it was the younger one.
    [Fact]
    public void An_order_that_still_had_all_units_afterwards_did_not_fill_the_purchase()
    {
        var fills = Match([Purchase(11, Placed.AddHours(1), 20)],
            Reading(1, MarketOrderState.Open, 100, Placed.AddMinutes(30), Placed.AddHours(2)),
            Reading(2, MarketOrderState.Open, 80, Placed.AddHours(2), Placed.AddHours(2)));

        Assert.Equal(2, fills[(1, 11)].OrderId);
    }

    [Fact]
    public void A_reading_from_before_the_purchase_rules_nothing_out()
    {
        var fills = Match([Purchase(11, Placed.AddHours(1), 20)], Reading(1, MarketOrderState.Open, 100, Placed.AddMinutes(30), Placed.AddMinutes(30)));

        Assert.Equal(1, fills[(1, 11)].OrderId);
    }

    [Fact]
    public void An_order_takes_no_more_units_than_it_traded_until_it_was_cancelled()
    {
        var fills = Match([Purchase(11, Placed.AddHours(1), 20), Purchase(12, Placed.AddHours(2), 20)],
            Reading(1, MarketOrderState.Cancelled, 80, Placed.AddHours(5), Placed.AddHours(5)));

        Assert.Equal((1L, 2L), (fills[(1, 11)].OrderId, fills[(1, 12)].OrderId));
    }

    [Fact]
    public void A_closed_order_fills_no_later_purchase()
    {
        var fills = Match([Purchase(11, Placed.AddHours(6), 20)], Reading(1, MarketOrderState.Cancelled, 0, Placed.AddHours(5), Placed.AddHours(5)));

        Assert.Equal(2, fills[(1, 11)].OrderId);
    }

    [Fact]
    public void An_order_with_station_range_does_not_fill_at_another_station()
    {
        var fills = Match([Purchase(11, Placed.AddHours(1), 20)], Reading(1, MarketOrderState.Open, 80, Placed.AddHours(2), Placed.AddHours(2), "station"));

        Assert.Equal(2, fills[(1, 11)].OrderId);
    }

    public void Dispose()
    {
        _esi.Dispose();
    }

    private void Reply(string body, TimeSpan cacheLeft)
    {
        _esi.Server.Reply(() =>
        {
            var response = EsiFixture.Json(body);
            response.Headers.CacheControl = new CacheControlHeaderValue { MaxAge = cacheLeft };

            return response;
        });
    }

    // Two orders of 100 units at the same price and market, the second placed a minute later.
    private static IReadOnlyDictionary<(long Owner, long TransactionId), PlacedOrder> Match(WalletTransaction[] purchases, params OrderReading[] readings)
    {
        PlacedOrder[] orders =
        [
            new PlacedOrder(1, 1, Placed, 34, OrderMarket, true, 10m, 100),
            new PlacedOrder(1, 2, Placed.AddMinutes(1), 34, OrderMarket, true, 10m, 100),
        ];

        return OrderFills.Match(orders, purchases, null, readings);
    }

    private static OrderReading Reading(long orderId, MarketOrderState state, long unitsLeft, DateTimeOffset firstSeen, DateTimeOffset lastSeen, string range = "5")
    {
        return new OrderReading(1, orderId, state, unitsLeft, range, firstSeen, lastSeen);
    }

    private static WalletTransaction Purchase(long id, DateTimeOffset at, int quantity)
    {
        return new WalletTransaction(id, 1, at, 34, quantity, 10m, 900, OtherStation, IsBuy: true, IsPersonal: true, 100 + id);
    }

    private static MarketOrder Listed(long unitsLeft)
    {
        return new MarketOrder(5, 34, EveIds.StationJita44, true, 5.5m, unitsLeft, 10, null, Placed);
    }
}
