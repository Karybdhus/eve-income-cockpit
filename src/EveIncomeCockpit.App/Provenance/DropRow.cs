using EveIncomeCockpit.Core.Provenance;

namespace EveIncomeCockpit.App.Provenance;

/// <summary>
/// A drop: when it first appeared, what, how many, what it is worth today, what was paid for it (null for found
/// goods and gifts), and the candidate behind it so the user can say where it came from.
/// </summary>
public sealed record DropRow(DropCandidate Candidate, string ItemName, decimal? Value, decimal? PaidPrice = null);
