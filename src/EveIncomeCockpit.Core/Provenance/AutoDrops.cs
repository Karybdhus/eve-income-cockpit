namespace EveIncomeCockpit.Core.Provenance;

/// <summary>
/// Drops need no confirmation (user, 2026-12-11): every detected rise counts as a drop unless the user marked it as
/// none. Detection decides alone: an earlier hand confirmation only undoes a rejection, so a rise detection no longer
/// finds (a move between characters scanned apart) is no drop even if it was confirmed by hand.
/// </summary>
public static class AutoDrops
{
    public static IReadOnlyList<DropCandidate> Of(
        IReadOnlyList<DropCandidate> detected, IReadOnlyDictionary<(int TypeId, DateTimeOffset FirstSeen), (DropCandidate Candidate, bool Confirmed)> decisions)
    {
        ArgumentNullException.ThrowIfNull(detected);
        ArgumentNullException.ThrowIfNull(decisions);

        return detected.Where(candidate => !decisions.TryGetValue((candidate.TypeId, candidate.FirstSeen), out var decision) || decision.Confirmed).ToList();
    }

    /// <summary>Detected rises the user marked as no drop; a rejection of a rise no longer detected is moot.</summary>
    public static IReadOnlyList<DropCandidate> Rejected(
        IReadOnlyList<DropCandidate> detected, IReadOnlyDictionary<(int TypeId, DateTimeOffset FirstSeen), (DropCandidate Candidate, bool Confirmed)> decisions)
    {
        ArgumentNullException.ThrowIfNull(detected);
        ArgumentNullException.ThrowIfNull(decisions);

        return detected.Where(candidate => decisions.TryGetValue((candidate.TypeId, candidate.FirstSeen), out var decision) && !decision.Confirmed)
            .OrderByDescending(candidate => candidate.FirstSeen)
            .ToList();
    }
}
