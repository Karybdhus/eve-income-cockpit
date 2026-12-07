namespace EveIncomeCockpit.Core.Income;

/// <summary>
/// What the user decided an unexplained payment is. Only <see cref="Income"/> and <see cref="EscalationSale"/> count as income.
/// Stored by name, so new kinds go at the end and existing names never change.
/// </summary>
public enum AssignmentKind
{
    LoanReceived,
    LoanRepayment,
    InternalTransfer,
    Gift,
    Income,
    Ignored,

    /// <summary>Ship replacement from a fleet or corporation: it makes up for a lost ship and fitting, it is no income.</summary>
    ShipReplacement,

    /// <summary>An escalation (DED site bookmark) sold to another player: ratting income of its own kind.</summary>
    EscalationSale,
}
