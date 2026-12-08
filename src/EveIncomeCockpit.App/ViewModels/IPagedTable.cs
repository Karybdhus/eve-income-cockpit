namespace EveIncomeCockpit.App.ViewModels;

/// <summary>
/// A table that shows as many rows as fit into the window, sorts across all its pages and remembers the user's column
/// widths.
/// </summary>
public interface IPagedTable
{
    /// <summary>The column sorted by the user, or null while the rows keep their loaded order.</summary>
    TableSort? Sort { get; }

    void FitRows(int rowsThatFit);

    void SortBy(TableSort sort);

    IReadOnlyList<double> SavedWidths();

    void SaveWidths(IEnumerable<double> widths);
}
