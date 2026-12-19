using Avalonia.Media;

using EveIncomeCockpit.App.Charts;
using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.App.ViewModels.Income;

/// <summary>One area of the overview comparison: its amount, the previous period's and the change; a drop is highlighted.</summary>
public sealed record ComparisonRowViewModel(string Name, IBrush Marker, string Current, string Previous, string Change, bool IsDrop)
{
    public static ComparisonRowViewModel Of(CategoryComparison row, bool hasPrevious)
    {
        ArgumentNullException.ThrowIfNull(row);

        return new ComparisonRowViewModel(
            UiText.CategoryName(row.Category),
            CategoryColors.For(row.Category),
            UiText.ShortIskOrNotFetched(row.Current),
            hasPrevious ? UiText.ShortIskOrNotFetched(row.Previous) : "",
            hasPrevious ? UiText.SignedShortIsk(row.Change) : "",
            row.Change < 0m);
    }
}
