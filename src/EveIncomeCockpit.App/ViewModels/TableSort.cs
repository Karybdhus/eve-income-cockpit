namespace EveIncomeCockpit.App.ViewModels;

/// <summary>The column a paged table is sorted by: the row property and the direction.</summary>
public sealed record TableSort(string Member, bool Descending)
{
    /// <summary>
    /// Sorts every row of the table, not only the page on screen, by the row property the column names. Texts compare
    /// in the user's culture; an empty value sorts before every other.
    /// </summary>
    public IReadOnlyList<TRow> Apply<TRow>(IReadOnlyList<TRow> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);

        if (typeof(TRow).GetProperty(Member) is not { } property)
        {
            return rows;
        }

        var comparer = Comparer<object?>.Create(CompareValues);

        return Descending
            ? [.. rows.OrderByDescending(row => property.GetValue(row), comparer)]
            : [.. rows.OrderBy(row => property.GetValue(row), comparer)];
    }

    private static int CompareValues(object? left, object? right)
    {
        return (left, right) switch
        {
            (null, null) => 0,
            (null, _) => -1,
            (_, null) => 1,
            (string text, string other) => StringComparer.CurrentCultureIgnoreCase.Compare(text, other),
            (IComparable comparable, _) => comparable.CompareTo(right),
            _ => 0,
        };
    }
}
