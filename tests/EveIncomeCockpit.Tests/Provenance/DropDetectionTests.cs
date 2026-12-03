using EveIncomeCockpit.Core.Provenance;

namespace EveIncomeCockpit.Tests.Provenance;

public sealed class DropDetectionTests
{
    private static readonly DateTimeOffset Day = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void A_rise_that_holds_and_no_purchase_explains_is_a_candidate()
    {
        var drops = DropDetection.Find(1, Points(1, 1, 2, 2), []);

        Assert.Equal(new DropCandidate(1, 1, Day.AddHours(2)), drops.Single());
    }

    [Fact]
    public void A_purchase_explains_the_rise()
    {
        Assert.Empty(DropDetection.Find(1, Points(1, 2, 2), [new QuantityFlow(Day.AddMinutes(30), 1)]));
    }

    [Fact]
    public void Listing_or_moving_dips_and_returns_without_a_drop()
    {
        Assert.Empty(DropDetection.Find(1, Points(2, 1, 1, 2, 2), []));
    }

    [Fact]
    public void A_one_off_spike_between_two_scans_is_no_drop()
    {
        Assert.Empty(DropDetection.Find(1, Points(1, 2, 1, 1), []));
    }

    [Fact]
    public void A_sold_module_that_drops_again_counts_once_more()
    {
        var drops = DropDetection.Find(1, Points(1, 1, 0, 1, 1), [new QuantityFlow(Day.AddHours(1.5), -1)]);

        Assert.Equal(1, drops.Single().Quantity);
    }

    private static List<QuantityPoint> Points(params long[] quantities)
    {
        return quantities.Select((quantity, hour) => new QuantityPoint(Day.AddHours(hour), quantity)).ToList();
    }
}
