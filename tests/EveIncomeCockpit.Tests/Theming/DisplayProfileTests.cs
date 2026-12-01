using EveIncomeCockpit.App.Preferences;

namespace EveIncomeCockpit.Tests.Theming;

public sealed class DisplayProfileTests
{
    [Theory]
    [InlineData(1920, 1080, "1920x1080")]
    [InlineData(2560, 1440, "2560x1440")]
    [InlineData(3440, 1440, "3440x1440")]
    [InlineData(3840, 2160, "3840x2160")]
    [InlineData(1366, 768, "1920x1080")]
    [InlineData(3840, 2400, "3840x2160")]
    public void A_detected_monitor_maps_to_the_closest_common_resolution(int width, int height, string expected)
    {
        Assert.Equal(expected, DisplayProfileCatalog.Closest(width, height).Id);
    }

    [Fact]
    public void Labels_show_plain_pixels()
    {
        Assert.Equal("3840 × 2160", DisplayProfileCatalog.Find("3840x2160")!.Label);
    }

    [Theory]
    [InlineData("3840x2160", 1.0, 1.5)]
    [InlineData("3840x2160", 1.5, 1.0)]
    [InlineData("2560x1440", 1.0, 1.25)]
    [InlineData("1920x1080", 1.25, 1.0)]
    [InlineData("5120x2880", 1.0, 2.0)]
    public void Zoom_adds_only_what_windows_scaling_does_not_cover(string profileId, double systemScaling, double expected)
    {
        var profile = DisplayProfileCatalog.Find(profileId)!;

        Assert.Equal(expected, ZoomCalculator.ZoomFor(profile, systemScaling));
    }
}
