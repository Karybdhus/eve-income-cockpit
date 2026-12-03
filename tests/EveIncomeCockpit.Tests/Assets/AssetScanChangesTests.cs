using EveIncomeCockpit.Core.Assets;

namespace EveIncomeCockpit.Tests.Assets;

public sealed class AssetScanChangesTests
{
    [Fact]
    public void An_unchanged_scan_stores_nothing()
    {
        AssetItem[] items = [AssetSamples.InStation(1, 587, 1), AssetSamples.Inside(2, 2048, 1, "HiSlot0")];

        Assert.True(AssetScanChanges.Between(items, [.. items]).IsEmpty);
    }

    [Fact]
    public void New_gone_and_changed_rows_are_recorded_and_a_moved_item_is_replaced()
    {
        AssetItem[] before = [AssetSamples.InStation(1, 587, 1), AssetSamples.Inside(2, 2048, 1, "HiSlot0"), AssetSamples.InStation(3, 34, 10)];
        AssetItem[] after = [AssetSamples.InStation(1, 587, 1), AssetSamples.InStation(2, 2048, 1), AssetSamples.InStation(4, 35, 5)];

        var changes = AssetScanChanges.Between(before, after);

        Assert.Equal([2L, 4L], changes.Added.Select(item => item.ItemId));
        Assert.Equal([2L, 3L], changes.RemovedItemIds);
    }
}
