using Avalonia.Media;

using EveIncomeCockpit.App.Theming;

namespace EveIncomeCockpit.App.ViewModels;

/// <summary>
/// A theme as shown in the picker: name plus a small background/accent swatch.
/// </summary>
public sealed class ThemeOptionViewModel(ThemePalette theme)
{
    public string Id { get; } = theme.Id;

    public string Name { get; } = theme.Name;

    public IBrush Background { get; } = new SolidColorBrush(theme.Background);

    public IBrush Accent { get; } = new SolidColorBrush(theme.Accent);
}
