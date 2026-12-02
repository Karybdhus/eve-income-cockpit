namespace EveIncomeCockpit.Core.Income;

/// <summary>
/// Unassigned incoming money of one journal type: how many entries and how much in total.
/// </summary>
public sealed record UnassignedGroup(string RefType, int Count, decimal Total);
