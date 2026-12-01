namespace EveIncomeCockpit.App.Preferences;

/// <summary>
/// The monitor the window is on: a stable key, its physical resolution and the scaling Windows already applies.
/// </summary>
public sealed record ScreenInfo(string Key, int PhysicalWidth, int PhysicalHeight, double SystemScaling)
{
    public static ScreenInfo Unknown { get; } = new("default", 1920, 1080, 1.0);
}
