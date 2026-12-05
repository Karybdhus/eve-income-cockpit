using EveIncomeCockpit.Core.Ratting;

namespace EveIncomeCockpit.App.Ratting;

/// <summary>One ratting entry of the journal: a bounty, its tax or an ESS payout.</summary>
public sealed record RattingEntryRow(DateTimeOffset At, string Character, RattingIncomeKind Kind, decimal Amount);
