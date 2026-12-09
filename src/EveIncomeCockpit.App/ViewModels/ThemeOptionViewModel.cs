using Avalonia;
using Avalonia.Media;

using EveIncomeCockpit.App.Theming;

namespace EveIncomeCockpit.App.ViewModels;

/// <summary>
/// A theme as shown in the picker: name plus a small background/accent swatch. "Follow system" shows the dark and
/// the light theme side by side.
/// </summary>
public sealed class ThemeOptionViewModel
{
    public ThemeOptionViewModel(ThemePalette theme)
    {
        ArgumentNullException.ThrowIfNull(theme);

        Id = theme.Id;
        Name = theme.Name;
        Background = new SolidColorBrush(theme.Background);
        Accent = new SolidColorBrush(theme.Accent);
    }

    private ThemeOptionViewModel(string id, string name, IBrush background, IBrush accent)
    {
        Id = id;
        Name = name;
        Background = background;
        Accent = accent;
    }

    public string Id { get; }

    public string Name { get; }

    public IBrush Background { get; }

    public IBrush Accent { get; }

    public static ThemeOptionViewModel FollowSystem()
    {
        var dark = ThemeCatalog.Find(ThemeCatalog.SystemDarkId);
        var light = ThemeCatalog.Find(ThemeCatalog.SystemLightId);
        var split = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(dark.Background, 0),
                new GradientStop(dark.Background, 0.5),
                new GradientStop(light.Background, 0.5),
                new GradientStop(light.Background, 1),
            },
        };

        return new ThemeOptionViewModel(ThemeCatalog.SystemId, UiText.ThemeFollowSystem, split, new SolidColorBrush(light.Accent));
    }
}
