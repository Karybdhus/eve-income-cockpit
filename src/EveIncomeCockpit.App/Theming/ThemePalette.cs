using Avalonia;
using Avalonia.Media;

namespace EveIncomeCockpit.App.Theming;

/// <summary>
/// The values a theme may change. Layout, spacing and structure are the same for every theme.
/// </summary>
public sealed record ThemePalette(
    string Id,
    string Name,
    bool IsDark,
    Color Background,
    Color Sidebar,
    Color Panel,
    Color Line,
    Color Text,
    Color Strong,
    Color Muted,
    Color Accent,
    Color OnAccent,
    Color Positive,
    Color Warning,
    Color Negative,
    CornerRadius Radius);
