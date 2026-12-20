using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Core.Buyback;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.Infrastructure.Buyback;

/// <summary>
/// Reads the Janice appraisals that open buyback contracts link to, so the buyback check measures them against
/// Janice without a click (user, 2026-12-20). Runs only with the user's Janice key; an appraisal already read is
/// never asked again, and a code Janice could not answer waits half an hour instead of being asked for every character.
/// </summary>
public sealed class JaniceAppraisalSource(JaniceClient janice, string id, DataModule owningModule, Func<IEnumerable<string>> contractTitles, TimeProvider clock)
    : ISyncSource
{
    private static readonly TimeSpan FailedCodeWaits = TimeSpan.FromMinutes(30);

    private readonly Dictionary<string, DateTimeOffset> _failedAt = new(StringComparer.Ordinal);
    private readonly Lock _gate = new();

    public string Id => id;

    public DataModule OwningModule => owningModule;

    public IReadOnlyList<string> RequiredScopes { get; } = [];

    public async Task<SyncSourceResult> RunAsync(SyncSourceContext context, CancellationToken cancellationToken)
    {
        if (!janice.HasKey)
        {
            return SyncSourceResult.Complete;
        }

        var codes = CodesToRead();
        var failed = await janice.ReadAsync(codes, cancellationToken).ConfigureAwait(false);
        RememberFailed(failed);

        return failed.Count == 0
            ? SyncSourceResult.Complete
            : SyncSourceResult.PartialCoverage($"{failed.Count} Janice appraisals could not be read.");
    }

    private List<string> CodesToRead()
    {
        var waitSince = clock.GetUtcNow() - FailedCodeWaits;

        lock (_gate)
        {
            return contractTitles()
                .Select(title => AppraisalLink.Find(title).Code)
                .OfType<string>()
                .Distinct(StringComparer.Ordinal)
                .Where(code => !_failedAt.TryGetValue(code, out var failedAt) || failedAt < waitSince)
                .ToList();
        }
    }

    private void RememberFailed(IReadOnlySet<string> failed)
    {
        var now = clock.GetUtcNow();

        lock (_gate)
        {
            foreach (var code in failed)
            {
                _failedAt[code] = now;
            }
        }
    }
}
