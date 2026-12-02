namespace EveIncomeCockpit.Core.Income;

/// <summary>
/// A user's decision about one journal entry. Income needs a category; every other kind has none.
/// </summary>
public sealed record ManualAssignment
{
    private ManualAssignment(AssignmentKind kind, IncomeCategory? category)
    {
        Kind = kind;
        Category = category;
    }

    public AssignmentKind Kind { get; }

    public IncomeCategory? Category { get; }

    public bool CountsAsIncome => Kind == AssignmentKind.Income;

    public static ManualAssignment AsIncome(IncomeCategory category)
    {
        return new ManualAssignment(AssignmentKind.Income, category);
    }

    public static ManualAssignment NotIncome(AssignmentKind kind)
    {
        if (kind == AssignmentKind.Income)
        {
            throw new ArgumentException("Income needs a category; use AsIncome.", nameof(kind));
        }

        return new ManualAssignment(kind, null);
    }
}
