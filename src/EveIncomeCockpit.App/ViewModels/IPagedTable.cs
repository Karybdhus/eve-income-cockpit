namespace EveIncomeCockpit.App.ViewModels;

/// <summary>
/// A table that shows as many rows as fit into the window and remembers the user's column widths.
/// </summary>
public interface IPagedTable
{
    void FitRows(int rowsThatFit);

    IReadOnlyList<double> SavedWidths();

    void SaveWidths(IEnumerable<double> widths);
}
