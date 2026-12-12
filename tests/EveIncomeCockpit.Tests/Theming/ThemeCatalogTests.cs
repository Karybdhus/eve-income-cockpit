using Avalonia.Media;

using EveIncomeCockpit.App.Theming;

namespace EveIncomeCockpit.Tests.Theming;

public sealed class ThemeCatalogTests
{
    public static TheoryData<string> ThemeIds()
    {
        var data = new TheoryData<string>();

        foreach (var theme in ThemeCatalog.All)
        {
            data.Add(theme.Id);
        }

        return data;
    }

    [Fact]
    public void The_seven_agreed_themes_exist_with_unique_ids_and_cockpit_for_an_unknown_id()
    {
        Assert.Equal(
            ["cockpit", "graphite", "daylight", "amarr", "gallente", "caldari", "minmatar"],
            ThemeCatalog.All.Select(theme => theme.Id));
        Assert.Equal("cockpit", ThemeCatalog.Find("unknown").Id);
    }

    [Fact]
    public void Following_the_system_is_the_default_and_picks_the_dark_or_light_theme()
    {
        Assert.Equal(ThemeCatalog.SystemId, ThemeCatalog.DefaultId);
        Assert.True(ThemeCatalog.Contains(ThemeCatalog.SystemId));
        Assert.Equal("cockpit", ThemeCatalog.Resolve(ThemeCatalog.SystemId, systemIsDark: true).Id);
        Assert.Equal("daylight", ThemeCatalog.Resolve(ThemeCatalog.SystemId, systemIsDark: false).Id);
        Assert.Equal("amarr", ThemeCatalog.Resolve("amarr", systemIsDark: false).Id);
    }

    [Theory]
    [MemberData(nameof(ThemeIds))]
    public void Text_stays_readable_on_every_surface(string id)
    {
        var theme = ThemeCatalog.Find(id);

        Assert.True(Contrast(theme.Text, theme.Background) >= 4.5, "text on background");
        Assert.True(Contrast(theme.Text, theme.Panel) >= 4.5, "text on panel");
        Assert.True(Contrast(theme.Muted, theme.Panel) >= 4.5, "muted text on panel");
        Assert.True(Contrast(theme.OnAccent, theme.Accent) >= 4.5, "button text on accent");
    }

    // Money in and out must read at a glance: readable, and apart from each other, the accent and the warnings.
    [Theory]
    [MemberData(nameof(ThemeIds))]
    public void Incoming_and_outgoing_amounts_are_readable_and_distinct(string id)
    {
        var theme = ThemeCatalog.Find(id);

        Assert.True(Contrast(theme.Positive, theme.Panel) >= 4.5, "incoming on panel");
        Assert.True(Contrast(theme.Negative, theme.Panel) >= 4.5, "outgoing on panel");
        Assert.True(Distance(theme.Negative, theme.Positive) >= 120, "outgoing apart from incoming");
        Assert.True(Distance(theme.Negative, theme.Accent) >= 60, "outgoing apart from the accent");
        Assert.True(Distance(theme.Negative, theme.Warning) >= 60, "outgoing apart from warnings");
    }

    // Republic Rust already stands for red; Imperial Gold keeps its surfaces free of a red cast.
    [Fact]
    public void Imperial_gold_has_no_red_cast()
    {
        var amarr = ThemeCatalog.Find("amarr");

        foreach (var surface in new[] { amarr.Background, amarr.Sidebar, amarr.Panel })
        {
            Assert.True(surface.G >= surface.B && surface.R - surface.G <= 8, $"surface {surface}");
        }
    }

    private static double Distance(Color first, Color second)
    {
        return Math.Sqrt(Math.Pow(first.R - second.R, 2) + Math.Pow(first.G - second.G, 2) + Math.Pow(first.B - second.B, 2));
    }

    // WCAG 2.x contrast ratio.
    private static double Contrast(Color first, Color second)
    {
        var lighter = Math.Max(Luminance(first), Luminance(second));
        var darker = Math.Min(Luminance(first), Luminance(second));

        return (lighter + 0.05) / (darker + 0.05);
    }

    private static double Luminance(Color color)
    {
        return (0.2126 * Channel(color.R)) + (0.7152 * Channel(color.G)) + (0.0722 * Channel(color.B));
    }

    private static double Channel(byte value)
    {
        var c = value / 255.0;

        return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
    }
}
