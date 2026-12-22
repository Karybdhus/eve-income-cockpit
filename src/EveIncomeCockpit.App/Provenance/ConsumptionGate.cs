using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.App.Provenance;

/// <summary>
/// Whether the stored data is consistent enough to record used-up units for good. Not while a sync runs, because
/// one character's assets may already be new while its sales or another character's assets are not. Not when assets
/// were read in a later run than the transactions, orders or contracts, because units that left through a sale,
/// a sell order or a contract would then look used up. A source that never ran for a character (module off) does not
/// block it.
/// </summary>
public sealed class ConsumptionGate(SyncRunStore runs, SyncHistory history)
{
    private const string Assets = "assets";

    private static readonly string[] Departures = ["wallet-transactions", "market-orders", "contracts"];

    public bool MayRecord(IReadOnlyCollection<string> characterIds)
    {
        ArgumentNullException.ThrowIfNull(characterIds);

        if (runs.OpenRunId() is not null)
        {
            return false;
        }

        var lastRuns = history.LastSuccessfulRuns([Assets, .. Departures]);

        return characterIds.All(characterId => IsConsistent(lastRuns, characterId));
    }

    private static bool IsConsistent(IReadOnlyDictionary<(string CharacterId, string SourceId), long> lastRuns, string characterId)
    {
        if (!lastRuns.TryGetValue((characterId, Assets), out var assetsRun))
        {
            return true;
        }

        return Departures.All(source => !lastRuns.TryGetValue((characterId, source), out var run) || run >= assetsRun);
    }
}
