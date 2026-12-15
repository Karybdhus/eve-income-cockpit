using EveIncomeCockpit.Core.Loyalty;

namespace EveIncomeCockpit.Tests.Loyalty;

public sealed class StorePurchaseDetectionTests
{
    private const long Pilot = 1;
    private const long Store = 1000100;
    private const long OtherStore = 1000200;
    private const int Launcher = 501;
    private const int Ammo = 502;
    private const int Implant = 503;
    private const int Insignia = 601;

    private static readonly DateTimeOffset Start = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    private static readonly LoyaltyOffer LauncherOffer = new(Store, 10, Launcher, 1, 20_000, 5_000_000m, [new OfferItem(Insignia, 2)]);
    private static readonly LoyaltyOffer AmmoOffer = new(Store, 11, Ammo, 5_000, 4_000, 3_000_000m, []);
    private static readonly LoyaltyOffer FreeImplant = new(Store, 12, Implant, 1, 1_500, 0m, []);

    private static readonly OfferCatalog Catalog = new([
        new OfferSet(Store, Start.AddDays(-1), [LauncherOffer, AmmoOffer, FreeImplant]),
        new OfferSet(OtherStore, Start.AddDays(-1), [new LoyaltyOffer(OtherStore, 20, Ammo, 5_000, 3_000, 2_500_000m, [])]),
    ]);

    [Fact]
    public void A_payment_of_one_offer_price_is_that_offer()
    {
        var detection = Detect([Payment(1, -5_000_000m)], Snapshots(Store), NoRise);

        var purchase = Assert.Single(detection.Purchases);
        Assert.Equal(LauncherOffer, purchase.Offer);
        Assert.Equal(1, purchase.Count);
        Assert.Equal(20_000, purchase.LpSpent);
        Assert.Equal([new OfferItem(Insignia, 2)], purchase.RequiredItems);
        Assert.Empty(detection.Unmatched);
    }

    [Fact]
    public void A_multiple_of_one_offer_price_buys_that_many()
    {
        var detection = Detect([Payment(1, -15_000_000m)], Snapshots(Store), Rise(Launcher, 3));

        var purchase = Assert.Single(detection.Purchases);
        Assert.Equal(3, purchase.Count);
        Assert.Equal(60_000, purchase.LpSpent);
        Assert.Equal(15_000_000m, purchase.IskPaid);
    }

    // 5,000,000 ISK is one launcher here or two ammo lots in the other store: the launcher arrived, so it is the launcher.
    [Fact]
    public void The_arrived_item_decides_between_fitting_offers()
    {
        var detection = Detect([Payment(1, -5_000_000m)], Snapshots(Store, OtherStore), Rise(Launcher, 1));

        Assert.Equal(LauncherOffer, Assert.Single(detection.Purchases).Offer);
    }

    [Fact]
    public void Fitting_offers_without_a_deciding_item_stay_unmatched()
    {
        var payment = Payment(1, -5_000_000m);

        var detection = Detect([payment], Snapshots(Store, OtherStore), NoRise);

        Assert.Empty(detection.Purchases);
        Assert.Equal([payment], detection.Unmatched);
    }

    [Fact]
    public void A_payment_no_offer_explains_stays_unmatched()
    {
        var payment = Payment(1, -1_234_567m);

        var detection = Detect([payment], Snapshots(Store), NoRise);

        Assert.Empty(detection.Purchases);
        Assert.Equal([payment], detection.Unmatched);
    }

    // 3,000 LP gone without a payment and two implants arrived: two free implants.
    [Fact]
    public void A_drop_without_payment_is_a_free_offer_when_its_item_arrived()
    {
        var snapshots = new[] { Read(0, Store, 10_000), Read(2, Store, 7_000) };

        var detection = Detect([], snapshots, Rise(Implant, 2));

        var purchase = Assert.Single(detection.Purchases);
        Assert.Equal(FreeImplant, purchase.Offer);
        Assert.Equal(2, purchase.Count);
        Assert.Equal(Start.AddHours(2), purchase.At);
        Assert.Null(purchase.PaymentRefId);
    }

    [Fact]
    public void A_drop_without_payment_and_without_item_is_no_purchase()
    {
        var snapshots = new[] { Read(0, Store, 10_000), Read(2, Store, 7_000) };

        var detection = Detect([], snapshots, NoRise);

        Assert.Empty(detection.Purchases);
    }

    // The paid launcher explains 20,000 of the 21,500 LP drop; the rest is one free implant.
    [Fact]
    public void A_paid_purchase_takes_its_points_before_free_offers_are_matched()
    {
        var snapshots = new[] { Read(0, Store, 30_000), Read(2, Store, 8_500) };

        var detection = Detect([Payment(1, -5_000_000m)], snapshots, (_, typeId, _, _) => typeId is Launcher or Implant ? 1 : 0);

        Assert.Equal([LauncherOffer, FreeImplant], detection.Purchases.Select(purchase => purchase.Offer));
    }

    // An offer that is not in the catalogue of a store the pilot holds points with does not fit.
    [Fact]
    public void Only_stores_the_character_holds_points_with_are_searched()
    {
        var detection = Detect([Payment(1, -2_500_000m)], Snapshots(Store), Rise(Ammo, 5_000));

        Assert.Empty(detection.Purchases);
    }

    // Both stores sell the launcher for 5,000,000 ISK, at 20,000 and 25,000 LP: the other store's points dropped by
    // exactly 25,000 around the payment, so it was bought there.
    [Fact]
    public void An_exact_points_drop_decides_between_stores_selling_the_arrived_item()
    {
        var dearer = new LoyaltyOffer(OtherStore, 21, Launcher, 1, 25_000, 5_000_000m, [new OfferItem(Insignia, 2)]);
        var catalog = new OfferCatalog([new OfferSet(Store, Start.AddDays(-1), [LauncherOffer]), new OfferSet(OtherStore, Start.AddDays(-1), [dearer])]);
        var snapshots = new[]
        {
            new LoyaltySnapshot(Pilot, Start, new Dictionary<long, long> { [Store] = 50_000, [OtherStore] = 50_000 }),
            new LoyaltySnapshot(Pilot, Start.AddHours(2), new Dictionary<long, long> { [Store] = 51_000, [OtherStore] = 25_000 }),
        };

        var detection = StorePurchaseDetection.Find([Payment(1, -5_000_000m)], snapshots, catalog, Rise(Launcher, 1));

        Assert.Equal(dearer, Assert.Single(detection.Purchases).Offer);
    }

    private static StoreDetection Detect(IReadOnlyList<StorePayment> payments, IReadOnlyList<LoyaltySnapshot> snapshots, ItemRise rise)
    {
        return StorePurchaseDetection.Find(payments, snapshots, Catalog, rise);
    }

    private static StorePayment Payment(int hour, decimal amount)
    {
        return new StorePayment(Pilot, 7_000 + hour, Start.AddHours(hour), amount);
    }

    private static LoyaltySnapshot[] Snapshots(params long[] corporations)
    {
        return [new LoyaltySnapshot(Pilot, Start, corporations.ToDictionary(corporation => corporation, _ => 100_000L))];
    }

    private static LoyaltySnapshot Read(int hour, long corporation, long points)
    {
        return new LoyaltySnapshot(Pilot, Start.AddHours(hour), new Dictionary<long, long> { [corporation] = points });
    }

    private static long NoRise(long characterId, int typeId, DateTimeOffset after, DateTimeOffset until)
    {
        return 0;
    }

    private static ItemRise Rise(int arrivedType, long units)
    {
        return (_, typeId, _, _) => typeId == arrivedType ? units : 0;
    }
}
