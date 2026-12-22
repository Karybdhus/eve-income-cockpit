using System.Text.Json;
using System.Text.Json.Serialization;

using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.Infrastructure.Assets;

/// <summary>
/// Validates the character asset and order responses. Anything malformed rejects the whole response;
/// nothing half-parsed is stored.
/// </summary>
public static class EsiAssetJson
{
    internal static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        NumberHandling = JsonNumberHandling.Strict,
    };

    public static IReadOnlyList<AssetItem> ParseAssets(string body)
    {
        return ParseList<AssetDto>(body, "assets").Select(dto => dto.ToItem()).ToList();
    }

    public static IReadOnlyList<MarketOrder> ParseOrders(string body)
    {
        return ParseList<OrderDto>(body, "orders").Select(dto => dto.ToOrder()).ToList();
    }

    internal static List<T> ParseList<T>(string body, string what)
        where T : class
    {
        try
        {
            var items = JsonSerializer.Deserialize<List<T?>>(body, Options);

            if (items is null || !items.TrueForAll(item => item is not null))
            {
                throw new SyncImportException($"ESI {what} must be a list.");
            }

            return items.ConvertAll(item => item!);
        }
        catch (JsonException error)
        {
            throw new SyncImportException($"ESI {what} are not valid data.", error);
        }
    }

    private sealed record AssetDto(
        long ItemId,
        int TypeId,
        long LocationId,
        string? LocationType,
        string? LocationFlag,
        long Quantity,
        bool IsSingleton,
        bool? IsBlueprintCopy)
    {
        public AssetItem ToItem()
        {
            if (ItemId <= 0 || TypeId <= 0 || LocationId <= 0 || Quantity <= 0)
            {
                throw new SyncImportException("Asset without id, type, location or quantity.");
            }

            return new AssetItem(ItemId, TypeId, LocationId, KindOf(LocationType), LocationFlag ?? string.Empty,
                Quantity, IsSingleton, IsBlueprintCopy ?? false);
        }

        private static AssetLocationKind KindOf(string? locationType)
        {
            return locationType switch
            {
                "station" => AssetLocationKind.Station,
                "solar_system" => AssetLocationKind.SolarSystem,
                "item" => AssetLocationKind.Item,
                "other" => AssetLocationKind.Other,
                _ => throw new SyncImportException("Asset with an unknown location type."),
            };
        }
    }

    private sealed record OrderDto(
        long OrderId,
        int TypeId,
        long LocationId,
        bool? IsBuyOrder,
        decimal Price,
        long VolumeRemain,
        long VolumeTotal,
        decimal? Escrow,
        DateTimeOffset Issued,
        string? Range,
        string? State)
    {
        public MarketOrder ToOrder()
        {
            if (OrderId <= 0 || TypeId <= 0 || Price < 0m || VolumeRemain < 0 || Issued == default)
            {
                throw new SyncImportException("Market order without id, type, price or volume.");
            }

            return new MarketOrder(OrderId, TypeId, LocationId, IsBuyOrder ?? false, Price, VolumeRemain, VolumeTotal, Escrow, Issued)
            {
                State = StateOf(State),
                Range = Range,
            };
        }

        // Only the order history names a state.
        private static MarketOrderState StateOf(string? state)
        {
            return state switch
            {
                null => MarketOrderState.Open,
                "cancelled" => MarketOrderState.Cancelled,
                "expired" => MarketOrderState.Expired,
                _ => throw new SyncImportException("Market order with an unknown state."),
            };
        }
    }
}
