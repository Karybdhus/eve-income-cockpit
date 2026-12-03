using EveIncomeCockpit.Core.Assets;

namespace EveIncomeCockpit.Tests.Assets;

/// <summary>
/// Small builders for asset tests.
/// </summary>
internal static class AssetSamples
{
    public static readonly DateTimeOffset At = new(2026, 12, 2, 10, 0, 0, TimeSpan.Zero);

    public static AssetItem InStation(long itemId, int typeId, long quantity, long stationId = EveIds.StationJita44, bool copy = false)
    {
        return new AssetItem(itemId, typeId, stationId, AssetLocationKind.Station, "Hangar", quantity, quantity == 1, copy);
    }

    public static AssetItem Inside(long itemId, int typeId, long parentId, string flag = "Cargo", long quantity = 1)
    {
        return new AssetItem(itemId, typeId, parentId, AssetLocationKind.Item, flag, quantity, quantity == 1, false);
    }

    public static ItemType Type(int typeId, int categoryId, int groupId = 1, int? metaGroupId = null)
    {
        return new ItemType(typeId, groupId, categoryId, metaGroupId, $"Type {typeId}", $"Typ {typeId}");
    }

    public static PriceBook Prices(params (int TypeId, decimal Bid, decimal Ask)[] quotes)
    {
        return new PriceBook(quotes.Select(quote => new JitaQuote(quote.TypeId, quote.Bid, quote.Ask, At)), new Dictionary<int, decimal>());
    }
}
