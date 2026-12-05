namespace EveIncomeCockpit.Core.Ratting;

/// <summary>One amount of ratting income: a bounty, the tax taken from it (negative), an ESS payout or a loot sale.</summary>
public sealed record RattingIncome(DateTimeOffset At, RattingIncomeKind Kind, decimal Amount);
