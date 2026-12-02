namespace EveIncomeCockpit.Core.Income;

/// <summary>
/// What the user decided an unexplained payment is. Only <see cref="Income"/> counts as income.
/// </summary>
public enum AssignmentKind
{
    LoanReceived,
    LoanRepayment,
    InternalTransfer,
    Gift,
    Income,
    Ignored,
}
