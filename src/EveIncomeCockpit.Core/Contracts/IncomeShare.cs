using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.Core.Contracts;

/// <summary>
/// Part of a contract receipt counted towards one income category; a null category is the part whose
/// items the app cannot sort, which stays unassigned.
/// </summary>
public sealed record IncomeShare(IncomeCategory? Category, decimal Amount);
