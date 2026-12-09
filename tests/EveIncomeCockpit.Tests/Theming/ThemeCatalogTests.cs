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
