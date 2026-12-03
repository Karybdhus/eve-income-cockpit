using EveIncomeCockpit.Infrastructure.Esi;
using EveIncomeCockpit.Infrastructure.Sync;
using EveIncomeCockpit.Tests.Esi;

namespace EveIncomeCockpit.Tests.Sync;

public sealed class SyncReadinessTests : IDisposable
{
    private readonly EsiFixture _esi = new();

    [Fact]
    public void Long_cached_public_data_does_not_push_the_next_sync_ahead()
    {
        var now = _esi.Clock.GetUtcNow();
        Store(EsiFixture.Wallet.CacheKey, now.AddMinutes(30));
        Store(new EsiRequest("/universe/types/34", "static").CacheKey, now.AddHours(15));

        var next = new SyncReadiness(_esi.Cache, _esi.Blocks, _esi.Clock).NextFullSync();

        Assert.Equal(now.AddMinutes(30), next);
    }

    [Fact]
    public void Only_public_data_in_the_cache_means_a_sync_brings_new_data()
    {
        Store(new EsiRequest("/universe/types/34", "static").CacheKey, _esi.Clock.GetUtcNow().AddHours(15));

        Assert.Null(new SyncReadiness(_esi.Cache, _esi.Blocks, _esi.Clock).NextFullSync());
    }

    public void Dispose()
    {
        _esi.Dispose();
    }

    private void Store(string cacheKey, DateTimeOffset expiresAt)
    {
        var now = _esi.Clock.GetUtcNow();
        _esi.Cache.Save(cacheKey, new EsiCacheEntry("[]", null, expiresAt, null, 1, now));
    }
}
