using EveIncomeCockpit.Core.Colonies;
using EveIncomeCockpit.Core.Provenance;

namespace EveIncomeCockpit.Tests.Colonies;

public sealed class PlanetaryOutputTests
{
    private const int Nanites = 2463;
    private static readonly DateTimeOffset Day = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void A_rise_without_purchase_is_picked_up_and_a_fall_without_sale_went_back()
    {
        var level = Level([0, 100, 100, 40], []);

        var movement = PlanetaryOutput.Of([level], Day, Day.AddDays(10)).Movements.Single();

        Assert.Equal(100, movement.PickedUp);
        Assert.Equal(60, movement.Returned);
        Assert.Equal(40, movement.Net);
    }

    // Bought units arrive by receipt and are no pickup; carried to the planets they count as input.
    [Fact]
    public void Bought_inputs_are_taken_off_by_their_receipt()
    {
        var level = Level([0, 500, 0], [new QuantityFlow(Day.AddHours(12), 500)]);

        var movement = PlanetaryOutput.Of([level], Day, Day.AddDays(10)).Movements.Single();

        Assert.Equal(0, movement.PickedUp);
        Assert.Equal(500, movement.Returned);
    }

    [Fact]
    public void A_sale_is_no_return_to_the_planets()
    {
        var level = Level([0, 100, 0], [new QuantityFlow(Day.AddHours(36), -100)]);

        var movement = PlanetaryOutput.Of([level], Day, Day.AddDays(10)).Movements.Single();

        Assert.Equal(100, movement.PickedUp);
        Assert.Equal(0, movement.Returned);
    }

    // The giver's last scan is a day old while the receiver already shows the goods: that point is skipped.
    [Fact]
    public void A_move_between_characters_scanned_apart_counts_nothing()
    {
        List<QuantityPoint> points =
        [
            new(Day, 100) { HoldersMeasuredSince = Day },
            new(Day.AddDays(1), 200) { HoldersMeasuredSince = Day },
            new(Day.AddDays(1).AddMinutes(1), 100) { HoldersMeasuredSince = Day.AddDays(1) },
        ];

        var result = PlanetaryOutput.Of([new AccountLevel(Nanites, points, [])], Day, Day.AddDays(10));

        Assert.Empty(result.Movements);
    }

    [Fact]
    public void Only_changes_inside_the_period_count_and_the_covered_time_is_clipped_to_it()
    {
        var level = Level([0, 100, 200, 300], []);

        var result = PlanetaryOutput.Of([level], Day.AddDays(1), Day.AddDays(2));

        Assert.Equal(100, result.Movements.Single().PickedUp);
        Assert.Equal(TimeSpan.FromDays(1), result.Observed);
    }

    private static AccountLevel Level(long[] dailyQuantities, IReadOnlyList<QuantityFlow> flows)
    {
        var points = dailyQuantities.Select((quantity, day) => new QuantityPoint(Day.AddDays(day), quantity)).ToList();

        return new AccountLevel(Nanites, points, flows);
    }
}
