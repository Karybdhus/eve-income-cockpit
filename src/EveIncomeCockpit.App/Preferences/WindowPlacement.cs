using System.Globalization;

using Avalonia;

namespace EveIncomeCockpit.App.Preferences;

/// <summary>
/// Where the main window stood when the app was last closed: position in screen pixels, size in
/// device-independent units and whether it was maximized. Size and position are the normal (not maximized) bounds,
/// so un-maximizing after a restart returns to the size the user chose.
/// </summary>
public sealed record WindowPlacement(int X, int Y, double Width, double Height, bool Maximized)
{
    // The part of the title bar that must lie on a screen so the user can still grab and move the window.
    private const double GrabWidth = 120;
    private const double GrabHeight = 24;

    public string Format()
    {
        return string.Join(
            ';',
            X.ToString(CultureInfo.InvariantCulture),
            Y.ToString(CultureInfo.InvariantCulture),
            Width.ToString(CultureInfo.InvariantCulture),
            Height.ToString(CultureInfo.InvariantCulture),
            Maximized ? "max" : "normal");
    }

    /// <summary>Null for a missing or damaged value: the window then opens with its default size.</summary>
    public static WindowPlacement? Parse(string? text)
    {
        var parts = text?.Split(';');

        if (parts is not { Length: 5 }
            || !int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var x)
            || !int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var y)
            || !double.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var width)
            || !double.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out var height)
            || width <= 0 || height <= 0)
        {
            return null;
        }

        return new WindowPlacement(x, y, width, height, parts[4] == "max");
    }

    /// <summary>
    /// True when the start of the title bar lies on one of the screens. A monitor that was unplugged or rearranged
    /// would otherwise open the window where nobody can see or move it.
    /// </summary>
    public bool IsReachableOn(IEnumerable<(PixelRect WorkingArea, double Scaling)> screens)
    {
        ArgumentNullException.ThrowIfNull(screens);

        foreach (var (workingArea, scaling) in screens)
        {
            var grab = new PixelRect(X, Y, (int)(Math.Min(Width, GrabWidth) * scaling), (int)(GrabHeight * scaling));
            var overlap = grab.Intersect(workingArea);

            if (overlap.Width >= grab.Width / 2 && overlap.Height >= grab.Height / 2)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The size shrunk to fit a screen's working area (in device-independent units), never grown.</summary>
    public (double Width, double Height) SizeWithin(PixelRect workingArea, double scaling)
    {
        var scale = scaling > 0 ? scaling : 1;

        return (Math.Min(Width, workingArea.Width / scale), Math.Min(Height, workingArea.Height / scale));
    }
}
