using System.Globalization;

using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Infrastructure.Industry;

namespace EveIncomeCockpit.Infrastructure.Assets;

/// <summary>
/// Item types and solar systems from CCP's static data export: shipped with the app and refreshed by the static data
/// update, so their names come without ESI requests. Ids the files do not hold return null; their sources then ask ESI
/// as before.
/// </summary>
public sealed class StaticUniverse
{
    private readonly ItemTypeFile? _types;
    private readonly SolarSystemFile? _systems;

    public StaticUniverse(string dataFolder)
    {
        _types = new ItemTypeFile(dataFolder);
        _systems = new SolarSystemFile(dataFolder);
    }

    private StaticUniverse()
    {
    }

    /// <summary>Knows nothing: every lookup goes to ESI.</summary>
    public static StaticUniverse None { get; } = new();

    /// <summary>The files the static data update refreshes.</summary>
    public IReadOnlyList<IStaticDataFile> Files => _types is null || _systems is null ? [] : [_types, _systems];

    /// <summary>Every published type of the static data; empty without it.</summary>
    public IReadOnlyCollection<ItemType> AllTypes => (IReadOnlyCollection<ItemType>?)_types?.Current.Values ?? [];

    public ItemType? Type(int typeId)
    {
        return _types?.Current.GetValueOrDefault(typeId);
    }

    public StaticSolarSystem? System(long systemId)
    {
        return _systems?.Current.GetValueOrDefault(systemId);
    }

    private sealed class ItemTypeFile(string dataFolder) : IStaticDataFile
    {
        private IReadOnlyDictionary<int, ItemType>? _current;

        public string DownloadedPath => Path.Combine(dataFolder, "item-types.tsv");

        public IReadOnlyDictionary<int, ItemType> Current => _current ??= Load();

        public IReadOnlyList<string> Tables { get; } = ["groups", "types"];

        public string Extract(Stream zip)
        {
            return SdeTypeExtractor.Extract(zip);
        }

        public void Reload()
        {
            _current = Load();
        }

        private Dictionary<int, ItemType> Load()
        {
            return StaticDataText.Choose(DownloadedPath, StaticDataText.Shipped("EveIncomeCockpit.Infrastructure.Assets.item-types.tsv"), Parse);
        }

        private static Dictionary<int, ItemType> Parse(string text)
        {
            return StaticDataText.Lines(text, 6)
                .Select(fields => new ItemType(Integer(fields[0]), Integer(fields[1]), Integer(fields[2]), fields[3].Length == 0 ? null : Integer(fields[3]), fields[4], fields[5]))
                .ToDictionary(type => type.TypeId);
        }

        private static int Integer(string field)
        {
            return int.Parse(field, CultureInfo.InvariantCulture);
        }
    }

    private sealed class SolarSystemFile(string dataFolder) : IStaticDataFile
    {
        private IReadOnlyDictionary<long, StaticSolarSystem>? _current;

        public string DownloadedPath => Path.Combine(dataFolder, "solar-systems.tsv");

        public IReadOnlyDictionary<long, StaticSolarSystem> Current => _current ??= Load();

        public IReadOnlyList<string> Tables { get; } = ["mapSolarSystems"];

        public string Extract(Stream zip)
        {
            return SdeSolarSystemExtractor.Extract(zip);
        }

        public void Reload()
        {
            _current = Load();
        }

        private Dictionary<long, StaticSolarSystem> Load()
        {
            return StaticDataText.Choose(DownloadedPath, StaticDataText.Shipped("EveIncomeCockpit.Infrastructure.Assets.solar-systems.tsv"), Parse);
        }

        private static Dictionary<long, StaticSolarSystem> Parse(string text)
        {
            return StaticDataText.Lines(text, 5)
                .Select(fields => new StaticSolarSystem(Long(fields[0]), Long(fields[1]), Long(fields[2]), decimal.Parse(fields[3], NumberStyles.Float, CultureInfo.InvariantCulture), fields[4]))
                .ToDictionary(system => system.SystemId);
        }

        private static long Long(string field)
        {
            return long.Parse(field, CultureInfo.InvariantCulture);
        }
    }
}

/// <summary>A solar system of the static data export.</summary>
public sealed record StaticSolarSystem(long SystemId, long ConstellationId, long RegionId, decimal Security, string Name);
