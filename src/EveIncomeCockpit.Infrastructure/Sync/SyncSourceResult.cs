namespace EveIncomeCockpit.Infrastructure.Sync;

/// <summary>
/// Outcome of a source that did not fail: complete, or valid but with gaps (for example missing contract items).
/// </summary>
public sealed record SyncSourceResult(bool IsComplete, string? Note)
{
    public static SyncSourceResult Complete { get; } = new(true, null);

    public static SyncSourceResult PartialCoverage(string note)
    {
        return new SyncSourceResult(false, note);
    }
}
