using EveIncomeCockpit.Core.Provenance;

namespace EveIncomeCockpit.App.Provenance;

/// <summary>
/// A drop: when it first appeared, what, how many, what it is worth today, and the candidate behind it so
/// the user can confirm or reject it.
/// </summary>
public sealed record DropRow(DropCandidate Candidate, string ItemName, decimal? Value);
