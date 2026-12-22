using Avalonia.Layout;

namespace EveIncomeCockpit.App.Views;

/// <summary>
/// Column edges on whole device pixels. With fractions the layout rounds a card up, and the last one of a row loses its
/// right border at some window widths.
/// </summary>
internal static class DevicePixels
{
    public static double Floor(Layoutable control, double position)
    {
        var scale = LayoutHelper.GetLayoutScale(control);

        return Math.Floor(position * scale) / scale;
    }
}
