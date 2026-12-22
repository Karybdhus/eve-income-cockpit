using EveIncomeCockpit.App.Charts;

namespace EveIncomeCockpit.Tests.Charts;

public sealed class ValueScaleTests
{
    private static readonly decimal[] RoundLeadingDigits = [1m, 2m, 5m];

    [Fact]
    public void Ticks_are_round_steps_from_zero_to_above_the_highest_value()
    {
        var scale = ValueScale.Around(0m, 1_800_000_000m);

        Assert.Equal(0m, scale.Bottom);
        Assert.Equal(2_000_000_000m, scale.Top);
        Assert.Equal([0m, 500_000_000m, 1_000_000_000m, 1_500_000_000m, 2_000_000_000m], scale.Ticks);
    }

    [Fact]
    public void Losses_reach_below_zero_and_zero_stays_a_tick()
    {
        var scale = ValueScale.Around(-2_200_000_000m, 2_600_000_000m);

        Assert.True(scale.Bottom <= -2_200_000_000m);
        Assert.True(scale.Top >= 2_600_000_000m);
        Assert.Contains(0m, scale.Ticks);
    }

    [Fact]
    public void Rounding_out_does_not_waste_more_than_a_third_of_the_height()
    {
        var scale = ValueScale.Around(-2_200_000_000m, 2_600_000_000m);

        Assert.True(scale.Top - scale.Bottom <= 4_800_000_000m * 1.3m);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(0, 0.4)]
    [InlineData(-37, 0)]
    public void Small_or_empty_ranges_still_have_steps(decimal lowest, decimal highest)
    {
        var scale = ValueScale.Around(lowest, highest);

        Assert.True(scale.Step > 0m);
        Assert.True(scale.Ticks.Count >= 2);
        Assert.True(scale.Bottom <= lowest && scale.Top >= highest);
    }

    [Fact]
    public void Steps_are_one_two_or_five_times_a_power_of_ten()
    {
        foreach (var highest in new[] { 7m, 130m, 9_999m, 45_000_000m, 54_614_188_285m })
        {
            var step = ValueScale.Around(0m, highest).Step;
            var leading = step / (decimal)Math.Pow(10, Math.Floor(Math.Log10((double)step)));

            Assert.Contains(leading, RoundLeadingDigits);
        }
    }

    [Fact]
    public void A_close_up_leaves_out_zero_but_never_covers_less_than_one_percent()
    {
        var month = ValueScale.Between(46_300_000_000m, 59_000_000_000m);
        var quietDay = ValueScale.Between(59_000_000_000m, 59_001_000_000m);

        Assert.InRange(month.Bottom, 40_000_000_000m, 46_300_000_000m);
        Assert.InRange(month.Top, 59_000_000_000m, 65_000_000_000m);
        Assert.True(quietDay.Top - quietDay.Bottom >= 590_000_000m);
    }

    [Theory]
    [InlineData(55.98, 59.03)]
    [InlineData(58.6, 59.0)]
    [InlineData(46.3, 59.0)]
    public void A_close_up_keeps_to_a_few_grid_lines(double lowest, double highest)
    {
        var scale = ValueScale.Between((decimal)lowest * 1_000_000_000m, (decimal)highest * 1_000_000_000m);

        Assert.InRange(scale.Ticks.Count, 3, 6);
    }
}
