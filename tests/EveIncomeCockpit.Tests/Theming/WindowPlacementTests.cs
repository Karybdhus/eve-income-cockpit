using Avalonia;

using EveIncomeCockpit.App.Preferences;

namespace EveIncomeCockpit.Tests.Theming;

public sealed class WindowPlacementTests
{
    private static readonly PixelRect FullHd = new(0, 0, 1920, 1040);

    [Fact]
    public void A_placement_survives_formatting_and_parsing()
    {
        var placement = new WindowPlacement(-1700, 120, 1440.5, 900, Maximized: true);

        Assert.Equal(placement, WindowPlacement.Parse(placement.Format()));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("10;20;abc;600;normal")]
    [InlineData("10;20;0;600;normal")]
    [InlineData("10;20;800")]
    public void A_missing_or_damaged_value_gives_no_placement(string? stored)
    {
        Assert.Null(WindowPlacement.Parse(stored));
    }

    [Fact]
    public void A_window_on_a_connected_screen_is_reachable()
    {
        var placement = new WindowPlacement(200, 100, 1280, 820, Maximized: false);

        Assert.True(placement.IsReachableOn([(FullHd, 1.0)]));
    }

    [Fact]
    public void A_window_on_an_unplugged_second_monitor_is_not_reachable()
    {
        var placement = new WindowPlacement(2200, 100, 1280, 820, Maximized: false);

        Assert.False(placement.IsReachableOn([(FullHd, 1.0)]));
    }

    [Fact]
    public void A_window_with_its_title_bar_above_the_screen_is_not_reachable()
    {
        var placement = new WindowPlacement(200, -500, 1280, 820, Maximized: false);

        Assert.False(placement.IsReachableOn([(FullHd, 1.0)]));
    }

    [Fact]
    public void A_window_on_a_monitor_left_of_the_primary_is_reachable()
    {
        var left = new PixelRect(-2560, 0, 2560, 1400);
        var placement = new WindowPlacement(-2400, 50, 1280, 820, Maximized: false);

        Assert.True(placement.IsReachableOn([(FullHd, 1.0), (left, 1.0)]));
    }

    [Fact]
    public void A_size_larger_than_the_screen_shrinks_to_its_working_area()
    {
        var placement = new WindowPlacement(0, 0, 3000, 2000, Maximized: false);

        Assert.Equal((1280d, 693.3333333333334d), placement.SizeWithin(FullHd, 1.5));
    }

    [Fact]
    public void A_size_that_fits_is_kept()
    {
        var placement = new WindowPlacement(0, 0, 1280, 820, Maximized: false);

        Assert.Equal((1280d, 820d), placement.SizeWithin(FullHd, 1.0));
    }
}
