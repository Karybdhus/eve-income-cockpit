using System.Text.Json;

using EveIncomeCockpit.Core.Colonies;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.Infrastructure.Colonies;

/// <summary>
/// Reads ESI's colony list and colony layouts. A colony of another owner or a negative amount rejects the whole read,
/// so the previous colonies stay.
/// </summary>
public static class EsiColonyJson
{
    public static IReadOnlyList<ColonyHeader> ParseList(string body, long characterId)
    {
        return EsiAssetJson.ParseList<HeaderDto>(body, "colonies").Select(dto => dto.ToHeader(characterId)).ToList();
    }

    public static IReadOnlyList<ColonyPin> ParsePins(string body)
    {
        try
        {
            var layout = JsonSerializer.Deserialize<LayoutDto>(body, EsiAssetJson.Options) ?? throw new SyncImportException("ESI colony layout is empty.");

            return (layout.Pins ?? throw new SyncImportException("ESI colony layout without pins.")).Select(pin => pin.ToPin()).ToList();
        }
        catch (JsonException error)
        {
            throw new SyncImportException("ESI colony layout is not valid data.", error);
        }
    }

    private sealed record HeaderDto(long PlanetId, long OwnerId, long SolarSystemId, string PlanetType, int UpgradeLevel, DateTimeOffset LastUpdate)
    {
        public ColonyHeader ToHeader(long characterId)
        {
            if (OwnerId != characterId)
            {
                throw new SyncImportException("ESI colony of another owner.");
            }

            return PlanetId > 0 && SolarSystemId > 0 && !string.IsNullOrWhiteSpace(PlanetType) && LastUpdate != default
                ? new ColonyHeader(PlanetId, SolarSystemId, PlanetType, UpgradeLevel, LastUpdate)
                : throw new SyncImportException("ESI colony without planet, system, type or update time.");
        }
    }

    private sealed record LayoutDto(List<PinDto>? Pins);

    private sealed record PinDto(
        long PinId,
        int TypeId,
        int? SchematicId,
        DateTimeOffset? ExpiryTime,
        DateTimeOffset? LastCycleStart,
        ExtractorDto? ExtractorDetails,
        FactoryDto? FactoryDetails,
        List<ContentDto>? Contents)
    {
        public ColonyPin ToPin()
        {
            if (PinId <= 0 || TypeId <= 0)
            {
                throw new SyncImportException("ESI colony pin without id or type.");
            }

            var contents = (Contents ?? []).Select(content => content.Amount < 0 || content.TypeId <= 0
                ? throw new SyncImportException("ESI colony pin with a negative amount.")
                : new PinContent(content.TypeId, content.Amount)).ToList();

            return new ColonyPin(PinId, TypeId, ExtractorDetails?.ProductTypeId, FactoryDetails?.SchematicId ?? SchematicId, ExpiryTime, contents)
            {
                LastCycleStart = LastCycleStart,
                Extraction = ExtractorDetails?.Rate(),
            };
        }
    }

    private sealed record ExtractorDto(int? ProductTypeId, int? CycleTime, long? QtyPerCycle)
    {
        public ExtractorRate? Rate()
        {
            return CycleTime is > 0 && QtyPerCycle is >= 0 ? new ExtractorRate(TimeSpan.FromSeconds(CycleTime.Value), QtyPerCycle.Value) : null;
        }
    }

    private sealed record FactoryDto(int SchematicId);

    private sealed record ContentDto(int TypeId, long Amount);
}

/// <summary>One entry of the colony list, before its layout is read.</summary>
public sealed record ColonyHeader(long PlanetId, long SolarSystemId, string PlanetType, int UpgradeLevel, DateTimeOffset LastUpdate);
