using Avalonia.Media;

namespace EveIncomeCockpit.App.Charts;

/// <summary>
/// The eight series hues of every chart, in a checked order (colour-vision separation and lightness band validated
/// against the panel colour of every theme), plus three greys for categories that are not an activity of their own.
/// Each slot has a dark and a light step; the brushes are shared, so a theme switch recolours open charts in place.
/// </summary>
public static class SeriesPalette
{
    private static readonly (SolidColorBrush Brush, Color Dark, Color Light)[] Slots =
    [
        Slot("#338ced", "#257de0"),
        Slot("#e76624", "#f47230"),
        Slot("#00a888", "#00b894"),
        Slot("#d28e05", "#f2a600"),
        Slot("#e24d8b", "#ee7fac"),
        Slot("#0aac23", "#008a17"),
        Slot("#9887ef", "#6a4ce2"),
        Slot("#eb6263", "#ec4647"),
        Slot("#b5b5b5", "#9a9a9a"),
        Slot("#7d7d7d", "#6b6b6b"),
        Slot("#5e5e5e", "#4d4d4d"),
    ];

    public static IBrush Blue => Slots[0].Brush;

    public static IBrush Orange => Slots[1].Brush;

    public static IBrush Aqua => Slots[2].Brush;

    public static IBrush Yellow => Slots[3].Brush;

    public static IBrush Magenta => Slots[4].Brush;

    public static IBrush Green => Slots[5].Brush;

    public static IBrush Violet => Slots[6].Brush;

    public static IBrush Red => Slots[7].Brush;

    public static IBrush LightGrey => Slots[8].Brush;

    public static IBrush Grey => Slots[9].Brush;

    public static IBrush DarkGrey => Slots[10].Brush;

    /// <summary>Called by the theme on the UI thread; light themes take the light steps.</summary>
    public static void Use(bool isDark)
    {
        foreach (var (brush, dark, light) in Slots)
        {
            brush.Color = isDark ? dark : light;
        }
    }

    private static (SolidColorBrush, Color, Color) Slot(string dark, string light)
    {
        var darkColor = Color.Parse(dark);

        return (new SolidColorBrush(darkColor), darkColor, Color.Parse(light));
    }
}
