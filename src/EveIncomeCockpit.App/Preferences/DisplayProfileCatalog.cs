namespace EveIncomeCockpit.App.Preferences;

/// <summary>
/// The selectable screen resolutions and the matching for a detected monitor.
/// </summary>
public static class DisplayProfileCatalog
{
    public const string AutomaticId = "auto";

    public static IReadOnlyList<DisplayProfile> All { get; } =
    [
        new("1920x1080", 1920, 1080, 1.0),
        new("2560x1080", 2560, 1080, 1.0),
        new("2560x1440", 2560, 1440, 1.25),
        new("3440x1440", 3440, 1440, 1.25),
        new("3840x2160", 3840, 2160, 1.5),
        new("5120x2880", 5120, 2880, 2.0),
    ];

    public static DisplayProfile? Find(string? id)
    {
        return All.FirstOrDefault(profile => profile.Id == id);
    }

    /// <summary>
    /// The profile whose vertical resolution is closest to the monitor's; height decides how much fits on screen.
    /// </summary>
    public static DisplayProfile Closest(int physicalWidth, int physicalHeight)
    {
        return All
            .OrderBy(profile => Math.Abs(profile.Height - physicalHeight))
            .ThenBy(profile => Math.Abs(profile.Width - physicalWidth))
            .First();
    }
}
