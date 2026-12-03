namespace EveIncomeCockpit.Core.Assets;

/// <summary>
/// The difference between the stored asset state and a new scan, so a scan stores only what changed.
/// A row that changed in any field (quantity, place, flag) counts as removed and added again.
/// </summary>
public sealed record AssetScanChanges(IReadOnlyList<AssetItem> Added, IReadOnlyList<long> RemovedItemIds)
{
    public bool IsEmpty => Added.Count == 0 && RemovedItemIds.Count == 0;

    public static AssetScanChanges Between(IReadOnlyCollection<AssetItem> stored, IReadOnlyCollection<AssetItem> scanned)
    {
        ArgumentNullException.ThrowIfNull(stored);
        ArgumentNullException.ThrowIfNull(scanned);

        var before = stored.ToDictionary(item => item.ItemId);
        var after = scanned.ToDictionary(item => item.ItemId);

        var added = scanned.Where(item => !before.TryGetValue(item.ItemId, out var old) || old != item).ToList();
        var removed = stored
            .Where(item => !after.TryGetValue(item.ItemId, out var current) || current != item)
            .Select(item => item.ItemId)
            .ToList();

        return new AssetScanChanges(added, removed);
    }
}
