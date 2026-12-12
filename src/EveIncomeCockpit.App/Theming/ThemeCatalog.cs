using Avalonia;
using Avalonia.Media;

namespace EveIncomeCockpit.App.Theming;

/// <summary>
/// The seven themes agreed in the design mockups. Names are inspired by EVE, without game art.
/// Colour order per theme: background, sidebar, panel, line, text, strong, muted,
/// accent, text on accent, positive (money in), warning, negative (money out). Negative is a red apart from the accent
/// and the warning, so outgoing amounts read as such at a glance in every theme. "Follow system" is the default: it picks the dark or light theme from the
/// operating system.
/// </summary>
public static class ThemeCatalog
{
    public const string SystemId = "system";
    public const string DefaultId = SystemId;
    public const string SystemDarkId = "cockpit";
    public const string SystemLightId = "daylight";

    public static IReadOnlyList<ThemePalette> All { get; } =
    [
        Create("cockpit", "Cockpit Dark", isDark: true, radius: 8,
            ["#0b1118", "#0f1720", "#111a24", "#303b47", "#d6dee6", "#eef3f7", "#8b9aa8", "#5ccfe6", "#04141a", "#6fdc8c", "#f2b866", "#ff7a85"]),
        Create("graphite", "Graphite Amber", isDark: true, radius: 16,
            ["#1a1917", "#141311", "#23211d", "#423e39", "#e8e4dc", "#f7f3ea", "#a7a094", "#f0b35a", "#1a1917", "#9fd39b", "#f0b35a", "#ff707e"]),
        Create("daylight", "Daylight", isDark: false, radius: 10,
            ["#eef0ec", "#e3e6e0", "#fbfbf9", "#cbcfc6", "#1d2420", "#101511", "#55605a", "#1d6b57", "#ffffff", "#1d7a3a", "#8a5a00", "#b3261e"]),
        Create("amarr", "Imperial Gold", isDark: true, radius: 6,
            ["#13110b", "#18150e", "#1f1b12", "#463d2a", "#ece4d1", "#fcf6e6", "#ada28a", "#e6bf4e", "#18150e", "#a9d18e", "#f0904e", "#ff6f86"]),
        Create("gallente", "Federation Teal", isDark: true, radius: 12,
            ["#0a1514", "#0d1b1a", "#102221", "#2a413f", "#d3e6e2", "#eef8f6", "#85a39e", "#4fd1b5", "#062019", "#8be38f", "#f2c46b", "#ff8f8f"]),
        Create("caldari", "State Steel", isDark: true, radius: 2,
            ["#0e1217", "#121820", "#171e27", "#333d48", "#d9e0e8", "#f4f7fa", "#93a0ae", "#7fa8d9", "#0a1220", "#8fd1a8", "#e6b86a", "#f08c94"]),
        Create("minmatar", "Republic Rust", isDark: true, radius: 5,
            ["#16110e", "#1c1511", "#231a15", "#46382f", "#e9dfd6", "#fbf4ec", "#a99a8c", "#d9653b", "#1c0f08", "#a5cf8b", "#e8b45c", "#ff7aa8"]),
    ];

    public static bool Contains(string? id)
    {
        return id == SystemId || All.Any(theme => theme.Id == id);
    }

    /// <summary>The palette to show for a stored choice; "follow system" depends on the system's dark setting.</summary>
    public static ThemePalette Resolve(string? id, bool systemIsDark)
    {
        return id == SystemId ? Find(systemIsDark ? SystemDarkId : SystemLightId) : Find(id);
    }

    public static ThemePalette Find(string? id)
    {
        return All.FirstOrDefault(theme => theme.Id == id) ?? All[0];
    }

    private static ThemePalette Create(string id, string name, bool isDark, int radius, string[] colors)
    {
        var c = colors.Select(Color.Parse).ToArray();

        return new ThemePalette(
            id, name, isDark,
            Background: c[0], Sidebar: c[1], Panel: c[2], Line: c[3],
            Text: c[4], Strong: c[5], Muted: c[6],
            Accent: c[7], OnAccent: c[8], Positive: c[9], Warning: c[10], Negative: c[11],
            Radius: new CornerRadius(radius));
    }
}
