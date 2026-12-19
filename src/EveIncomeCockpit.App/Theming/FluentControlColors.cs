using Avalonia.Controls;
using Avalonia.Media;

namespace EveIncomeCockpit.App.Theming;

/// <summary>
/// Gives the built-in Fluent controls (drop-downs, date pickers, popups, text boxes, tables, expanders)
/// the colours of the active theme, so no plain black or white popup breaks the look.
/// Keys the Fluent theme does not know are simply ignored. The system accent colours are replaced as well,
/// because checkboxes, list and table selections take them straight from the operating system.
/// </summary>
public static class FluentControlColors
{
    public static void Apply(IResourceDictionary resources, ThemePalette theme)
    {
        ArgumentNullException.ThrowIfNull(resources);
        ArgumentNullException.ThrowIfNull(theme);

        var panel = new SolidColorBrush(theme.Panel);
        var background = new SolidColorBrush(theme.Background);
        var line = new SolidColorBrush(theme.Line);
        var text = new SolidColorBrush(theme.Text);
        var muted = new SolidColorBrush(theme.Muted);
        var accent = new SolidColorBrush(theme.Accent);

        Set(resources, panel, "ComboBoxDropDownBackground", "FlyoutPresenterBackground", "MenuFlyoutPresenterBackground",
            "ToolTipBackground", "CalendarViewBackground", "ComboBoxBackground", "CalendarDatePickerBackground",
            "TextControlBackground", "ExpanderHeaderBackground", "DataGridColumnHeaderBackgroundBrush");
        Set(resources, background, "TextControlBackgroundFocused", "ExpanderContentBackground");
        Set(resources, line, "ComboBoxDropDownBorderBrush", "FlyoutBorderThemeBrush", "MenuFlyoutPresenterBorderBrush",
            "ComboBoxBorderBrush", "CalendarDatePickerBorderBrush", "CalendarViewBorderBrush", "TextControlBorderBrush",
            "ExpanderHeaderBorderBrush", "ExpanderContentBorderBrush", "ComboBoxBackgroundPointerOver",
            "CalendarDatePickerBackgroundPointerOver", "TextControlBackgroundPointerOver", "ComboBoxItemBackgroundPointerOver",
            "ComboBoxBackgroundPressed", "ComboBoxItemBackgroundPressed", "ExpanderHeaderBackgroundPointerOver");
        Set(resources, text, "ComboBoxForeground", "ComboBoxItemForeground", "CalendarDatePickerForeground",
            "CalendarViewForeground", "TextControlForeground", "ExpanderHeaderForeground", "ToolTipForeground",
            "DataGridColumnHeaderForegroundBrush");
        Set(resources, muted, "ComboBoxPlaceHolderForeground", "TextControlPlaceholderForeground", "ComboBoxDropDownGlyphForeground");
        Set(resources, accent, "ComboBoxItemBackgroundSelected", "ComboBoxItemBackgroundSelectedPointerOver",
            "CalendarViewSelectedBorderBrush", "CalendarViewTodayBackground", "TextControlBorderBrushFocused",
            "ComboBoxBorderBrushFocused");
        Set(resources, new SolidColorBrush(theme.OnAccent), "ComboBoxItemForegroundSelected", "CalendarViewTodayForeground",
            "CheckBoxCheckGlyphForegroundChecked", "CheckBoxCheckGlyphForegroundCheckedPointerOver", "CheckBoxCheckGlyphForegroundCheckedPressed");
        SetAccentColors(resources, theme.Accent);
    }

    private static void SetAccentColors(IResourceDictionary resources, Color accent)
    {
        foreach (var key in AccentColorKeys)
        {
            resources[key] = accent;
        }
    }

    private static readonly string[] AccentColorKeys =
    [
        "SystemAccentColor", "SystemAccentColorDark1", "SystemAccentColorDark2", "SystemAccentColorDark3",
        "SystemAccentColorLight1", "SystemAccentColorLight2", "SystemAccentColorLight3",
    ];

    private static void Set(IResourceDictionary resources, IBrush brush, params string[] keys)
    {
        foreach (var key in keys)
        {
            resources[key] = brush;
        }
    }
}
