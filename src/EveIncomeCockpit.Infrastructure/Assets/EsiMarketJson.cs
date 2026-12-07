using System.Text.Json;

using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.Infrastructure.Assets;

/// <summary>
/// Validates the public market and universe responses used for pricing and item types.
/// </summary>
public static class EsiMarketJson
{
    // Dogma attribute that carries the meta group (faction, officer, deadspace, abyssal, ...).
    private const int MetaGroupAttribute = 1692;

    public static IReadOnlyList<RegionOrder> ParseRegionOrders(string body)
    {
        return EsiAssetJson.ParseList<RegionOrderDto>(body, "market orders").Select(dto => dto.ToOrder()).ToList();
    }

    /// <summary>Positive CCP average prices by type; entries without one are left out, never 0.</summary>
    public static IReadOnlyDictionary<int, decimal> ParseAveragePrices(string body)
    {
        return EsiAssetJson.ParseList<AveragePriceDto>(body, "market prices")
            .Where(dto => dto.TypeId > 0 && dto.AveragePrice > 0m)
            .GroupBy(dto => dto.TypeId)
            .ToDictionary(group => group.Key, group => group.First().AveragePrice!.Value);
    }

    public static (int GroupId, string Name, int? MetaGroupId) ParseType(string body, int typeId)
    {
        var dto = Parse<TypeDto>(body, "type");

        if (dto.TypeId != typeId || dto.GroupId <= 0 || string.IsNullOrWhiteSpace(dto.Name))
        {
            throw new SyncImportException("Item type without id, group or name.");
        }

        var meta = dto.DogmaAttributes?.FirstOrDefault(attribute => attribute.AttributeId == MetaGroupAttribute);

        return (dto.GroupId, dto.Name, meta is null ? null : (int)meta.Value);
    }

    /// <summary>The name of a station or solar system.</summary>
    public static string ParseName(string body)
    {
        var dto = Parse<NamedDto>(body, "location");

        return string.IsNullOrWhiteSpace(dto.Name) ? throw new SyncImportException("Location without name.") : dto.Name;
    }

    /// <summary>The name, type and solar system of a player structure; the type is optional in CCP's answer.</summary>
    public static (string Name, int? TypeId, long SolarSystemId) ParseStructure(string body)
    {
        var dto = Parse<StructureDto>(body, "structure");

        return string.IsNullOrWhiteSpace(dto.Name) || dto.SolarSystemId <= 0
            ? throw new SyncImportException("Structure without name or solar system.")
            : (dto.Name, dto.TypeId is > 0 ? dto.TypeId : null, dto.SolarSystemId);
    }

    public static (string Name, decimal Security) ParseSystem(string body)
    {
        var dto = Parse<SystemDto>(body, "solar system");

        return string.IsNullOrWhiteSpace(dto.Name) || dto.SecurityStatus is not { } security
            ? throw new SyncImportException("Solar system without name or security.")
            : (dto.Name, security);
    }

    public static (int CategoryId, string Name) ParseGroup(string body, int groupId)
    {
        var dto = Parse<GroupDto>(body, "group");

        return dto.GroupId == groupId && dto.CategoryId > 0 && !string.IsNullOrWhiteSpace(dto.Name)
            ? (dto.CategoryId, dto.Name)
            : throw new SyncImportException("Item group without category or name.");
    }

    private static T Parse<T>(string body, string what)
        where T : class
    {
        try
        {
            return JsonSerializer.Deserialize<T>(body, EsiAssetJson.Options) ?? throw new SyncImportException($"ESI {what} is empty.");
        }
        catch (JsonException error)
        {
            throw new SyncImportException($"ESI {what} is not valid data.", error);
        }
    }

    private sealed record RegionOrderDto(long OrderId, int TypeId, long LocationId, bool IsBuyOrder, decimal Price)
    {
        public RegionOrder ToOrder()
        {
            return OrderId > 0 && TypeId > 0 && Price >= 0m
                ? new RegionOrder(OrderId, TypeId, LocationId, IsBuyOrder, Price)
                : throw new SyncImportException("Market order without id, type or price.");
        }
    }

    private sealed record AveragePriceDto(int TypeId, decimal? AveragePrice);

    private sealed record TypeDto(int TypeId, int GroupId, string Name, IReadOnlyList<DogmaAttributeDto>? DogmaAttributes);

    // Dogma values are physical attributes, not ISK, and some exceed decimal (mass of compressed ore: 1e35).
    private sealed record DogmaAttributeDto(int AttributeId, double Value);

    private sealed record GroupDto(int GroupId, int CategoryId, string? Name);

    private sealed record NamedDto(string? Name);

    private sealed record StructureDto(string? Name, int? TypeId, long SolarSystemId);

    private sealed record SystemDto(string? Name, decimal? SecurityStatus);
}
