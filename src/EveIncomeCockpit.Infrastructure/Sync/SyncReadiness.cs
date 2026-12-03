using EveIncomeCockpit.Infrastructure.Esi;

namespace EveIncomeCockpit.Infrastructure.Sync;

/// <summary>
/// When a full sync brings new data again: once every cached ESI answer has expired and no pause is running.
/// Before that a sync is allowed but only repeats what is already stored.
/// </summary>
public sealed class SyncReadiness(EsiCacheStore cache, EsiRateBlockStore blocks, TimeProvider clock)
{
    /// <summary>The time a full sync makes sense again, or null if it does now.</summary>
    public DateTimeOffset? NextFullSync()
    {
        var latest = Later(cache.LatestCharacterExpiry(), blocks.LatestBlock());

        return latest is { } time && time > clock.GetUtcNow() ? time : null;
    }

    private static DateTimeOffset? Later(DateTimeOffset? first, DateTimeOffset? second)
    {
        if (first is null || second is null)
        {
            return first ?? second;
        }

        return first > second ? first : second;
    }
}
