namespace EveIncomeCockpit.Core.Income;

/// <summary>
/// A user's decision about one journal entry. Income needs a category, an escalation sale always counts as ratting;
/// every other kind has none.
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

    public bool CountsAsIncome => Category is not null;

    public static ManualAssignment AsIncome(IncomeCategory category)
    {
        return new ManualAssignment(AssignmentKind.Income, category);
    }

    public static ManualAssignment EscalationSale()
    {
        return new ManualAssignment(AssignmentKind.EscalationSale, IncomeCategory.Ratting);
    }

    public static ManualAssignment NotIncome(AssignmentKind kind)
    {
        if (kind is AssignmentKind.Income or AssignmentKind.EscalationSale)
        {
            throw new ArgumentException("Income kinds carry a category; use AsIncome or EscalationSale.", nameof(kind));
        }

        return new ManualAssignment(kind, null);
    }
}
