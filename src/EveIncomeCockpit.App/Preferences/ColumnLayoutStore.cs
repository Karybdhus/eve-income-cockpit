using System.Globalization;

using EveIncomeCockpit.Infrastructure.Settings;

namespace EveIncomeCockpit.App.Preferences;

/// <summary>
/// Remembers the column widths the user set per table, so a narrow character column stays narrow.
/// </summary>
public sealed class ColumnLayoutStore(AppSettingsStore store)
{
    private const string KeyPrefix = "ui.columns.";

    /// <summary>Stored widths in column order; empty when the table still uses its defaults.</summary>
    public IReadOnlyList<double> Widths(string tableKey)
    {
        var stored = store.Get(KeyPrefix + tableKey);

        if (string.IsNullOrEmpty(stored))
        {
            return [];
        }

        var parts = stored.Split(';');
        var widths = new List<double>();

        foreach (var part in parts)
        {
            if (!double.TryParse(part, NumberStyles.Float, CultureInfo.InvariantCulture, out var width) || width <= 0)
            {
                return [];
            }

            widths.Add(width);
        }

        return widths;
    }

    public void SaveWidths(string tableKey, IEnumerable<double> widths)
    {
        var text = string.Join(";", widths.Select(width => Math.Round(width).ToString(CultureInfo.InvariantCulture)));
        store.Set(KeyPrefix + tableKey, text);
    }
}
