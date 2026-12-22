using EveIncomeCockpit.Core.Assets;

namespace EveIncomeCockpit.Tests.Assets;

public sealed class WealthHistoryTests
{
    private static readonly AssetValue Assets = new(1000m, 0m, new Dictionary<WealthCategory, decimal>(), 1, 0, 0);
    private static readonly DateTimeOffset At = AssetSamples.At;

    [Fact]
    public void Hourly_points_sum_last_observations_without_inventing_old_measurements_and_mark_gaps()
    {
        WealthSnapshot[] snapshots =
        [
            new("1", At, 100m, Assets, 0m, 0m),
            new("2", At.AddHours(1), 50m, Assets, 0m, 5m),
            new("1", At.AddHours(26), 200m, Assets, 0m, 0m),
            new("2", At.AddHours(27), null, Assets, 0m, 0m),
        ];

        var points = WealthHistory.Build([], snapshots, HistoryResolution.Hourly, TimeZoneInfo.Utc);

        Assert.Equal([1100m, 2150m, 2250m, null], points.Select(point => point.Secured));
        Assert.Equal([false, false, true, false], points.Select(point => point.GapBefore));
        Assert.Equal(5m, points[1].Pending);
    }

    [Fact]
    public void Several_measurements_in_one_hour_become_one_point_at_the_last_of_them()
    {
        WealthSnapshot[] snapshots =
        [
            new("1", At.AddMinutes(5), 100m, Assets, 0m, 0m),
            new("2", At.AddMinutes(40), 50m, Assets, 0m, 0m),
        ];

        var point = Assert.Single(WealthHistory.Build([], snapshots, HistoryResolution.Hourly, TimeZoneInfo.Utc));

        Assert.Equal(At.AddMinutes(40), point.Time);
        Assert.Equal(2150m, point.Secured);
    }

    [Fact]
    public void Daily_points_take_the_last_stand_of_each_day_and_mark_a_day_without_measurement()
    {
        WealthSnapshot[] snapshots =
        [
            new("1", At, 100m, Assets, 0m, 0m),
            new("1", At.AddHours(5), 300m, Assets, 0m, 0m),
            new("1", At.AddDays(1), 400m, Assets, 0m, 0m),
            new("1", At.AddDays(3), 500m, Assets, 0m, 0m),
        ];

        var points = WealthHistory.Build([], snapshots, HistoryResolution.Daily, TimeZoneInfo.Utc);

        Assert.Equal([1300m, 1400m, 1500m], points.Select(point => point.Secured));
        Assert.Equal([false, false, true], points.Select(point => point.GapBefore));
    }

    [Fact]
    public void A_character_measured_before_the_period_counts_from_the_first_point()
    {
        var before = new WealthSnapshot("1", At.AddDays(-2), 100m, Assets, 0m, 0m);
        WealthSnapshot[] inside = [new("2", At, 50m, Assets, 0m, 0m)];

        var point = Assert.Single(WealthHistory.Build([before], inside, HistoryResolution.Daily, TimeZoneInfo.Utc));

        Assert.Equal(2150m, point.Secured);
    }

    // A day with one sync would be a lone dot; the stand before it makes it a course.
    [Fact]
    public void The_history_starts_at_the_last_stand_before_the_period()
    {
        var before = new WealthSnapshot("1", At.AddHours(-14), 100m, Assets, 0m, 20m);
        WealthSnapshot[] inside = [new("1", At, 150m, Assets, 0m, 30m)];

        var points = WealthHistory.BuildWithStart([before], inside, HistoryResolution.Hourly, TimeZoneInfo.Utc);

        Assert.Equal([1120m, 1180m], points.Select(point => point.Overall));
        Assert.False(points[1].GapBefore);
    }

    [Fact]
    public void Without_an_earlier_stand_the_history_starts_at_the_first_measurement_not_at_the_end_of_that_day()
    {
        WealthSnapshot[] inside = [new("1", At, 100m, Assets, 0m, 0m), new("1", At.AddHours(5), 300m, Assets, 0m, 0m)];

        var points = WealthHistory.BuildWithStart([], inside, HistoryResolution.Daily, TimeZoneInfo.Utc);

        Assert.Equal([1100m, 1300m], points.Select(point => point.Overall));
    }

    // A partial first hour would let the wealth seem to jump once the second character is read.
    [Fact]
    public void Characters_first_measured_on_the_same_day_form_the_start_together()
    {
        WealthSnapshot[] inside =
        [
            new("1", At, 100m, Assets, 0m, 0m),
            new("2", At.AddHours(2), 5000m, Assets, 0m, 0m),
            new("2", At.AddHours(4), 5100m, Assets, 0m, 0m),
        ];

        var points = WealthHistory.BuildWithStart([], inside, HistoryResolution.Hourly, TimeZoneInfo.Utc);

        Assert.Equal([7100m, 7200m], points.Select(point => point.Overall));
    }
}
