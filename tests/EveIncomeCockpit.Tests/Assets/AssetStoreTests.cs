using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Tests.Esi;

namespace EveIncomeCockpit.Tests.Assets;

public sealed class AssetStoreTests : IDisposable
{
    private readonly EsiFixture _esi = new();
    private readonly AssetStore _store;

    public AssetStoreTests()
    {
        _store = new AssetStore(_esi.DatabasePath);
    }

    [Fact]
    public void The_first_scan_is_the_opening_stock_and_is_never_rebased_by_later_scans()
    {
        AssetItem[] opening = [AssetSamples.InStation(1, 587, 1), AssetSamples.Inside(2, 2048, 1, "HiSlot0")];
        AssetItem[] later = [AssetSamples.InStation(1, 587, 1), AssetSamples.InStation(2, 2048, 1), AssetSamples.InStation(3, 34, 5)];

        _store.SaveScan("1", AssetSamples.At, opening);
        _store.SaveScan("1", AssetSamples.At.AddHours(1), later);

        Assert.Equal(opening, _store.OpeningItems("1").OrderBy(item => item.ItemId));
        Assert.Equal(later, _store.CurrentItems("1").OrderBy(item => item.ItemId));
        Assert.False(_store.LatestScan("1")!.IsOpening);
    }

    [Fact]
    public void An_empty_first_scan_is_still_the_opening_stock()
    {
        _store.SaveScan("1", AssetSamples.At, []);

        Assert.True(_store.LatestScan("1")!.IsOpening);
        Assert.Empty(_store.OpeningItems("1"));
    }

    [Fact]
    public void An_unchanged_scan_only_confirms_the_stored_state()
    {
        AssetItem[] items = [AssetSamples.InStation(1, 587, 1)];
        _store.SaveScan("1", AssetSamples.At, items);
        var first = _store.LatestScan("1")!;

        _store.SaveScan("1", AssetSamples.At.AddHours(2), items);

        var latest = _store.LatestScan("1")!;
        Assert.Equal(first.ScanId, latest.ScanId);
        Assert.Equal(AssetSamples.At.AddHours(2), latest.ConfirmedAt);
    }

    [Fact]
    public void Characters_are_kept_apart()
    {
        _store.SaveScan("1", AssetSamples.At, [AssetSamples.InStation(1, 587, 1)]);
        _store.SaveScan("2", AssetSamples.At, [AssetSamples.InStation(2, 34, 1)]);

        Assert.Equal([1L], _store.CurrentItems("1").Select(item => item.ItemId));
        Assert.True(_store.LatestScan("2")!.IsOpening);
    }

    public void Dispose()
    {
        _esi.Dispose();
    }
}
