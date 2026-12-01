using System.Globalization;

namespace EveIncomeCockpit.App.Preferences;

/// <summary>
/// A common screen resolution with the overall scale that keeps the app comfortably readable on it.
/// </summary>
public sealed record DisplayProfile(string Id, int Width, int Height, double Scale)
{
    public string Label => string.Create(CultureInfo.InvariantCulture, $"{Width} × {Height}");
}
