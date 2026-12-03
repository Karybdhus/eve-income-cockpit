namespace EveIncomeCockpit.Infrastructure.Contracts;

/// <summary>
/// Shared ESI settings of the personal contract routes.
/// </summary>
internal static class ContractRoutes
{
    /// <summary>ESI's rate limit group for character contract routes.</summary>
    public const string RateGroup = "char-contract";

    /// <summary>
    /// At most this many item lists per character and run. Contract calls are paced to one per 600 ms, so a long
    /// history is spread over several runs instead of blocking the sync; open contracts are read first.
    /// </summary>
    public const int ItemReadsPerRun = 60;

    /// <summary>How long a stored contract list counts as current for pending value (ESI caches it 5 minutes).</summary>
    public static readonly TimeSpan Freshness = TimeSpan.FromMinutes(90);
}
