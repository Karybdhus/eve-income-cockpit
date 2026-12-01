namespace EveIncomeCockpit.App.Preferences;

/// <summary>
/// Turns the chosen display profile into the zoom the app applies on top of the Windows scaling.
/// </summary>
public static class ZoomCalculator
{
    public const double MaximumZoom = 2.0;

    /// <summary>
    /// Windows scaling already enlarges everything, so only the remaining factor is applied.
    /// The app never shrinks below the size Windows chose for the monitor.
    /// </summary>
    public static double ZoomFor(DisplayProfile profile, double systemScaling)
    {
        var scaling = systemScaling > 0 ? systemScaling : 1.0;
        var remaining = profile.Scale / scaling;

        return Math.Round(Math.Clamp(remaining, 1.0, MaximumZoom), 2);
    }
}
