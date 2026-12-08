using System.Globalization;

using EveIncomeCockpit.Core.Colonies;
using EveIncomeCockpit.Infrastructure.Storage;

using Microsoft.Data.Sqlite;

namespace EveIncomeCockpit.Infrastructure.Colonies;

/// <summary>
/// The current colonies of all characters. A read replaces one character's colonies in one transaction, so an
/// abandoned colony disappears and a failed read keeps the previous ones.
/// </summary>
public sealed class ColonyStore(string databasePath, PlanetSchematicLibrary? schematics = null)
{
    public void Replace(string characterId, DateTimeOffset readAt, IReadOnlyCollection<Colony> colonies)
    {
        ArgumentNullException.ThrowIfNull(colonies);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var transaction = connection.BeginTransaction();

        foreach (var table in new[] { "colony_contents", "colony_pins", "colonies" })
        {
            Execute(connection, $"DELETE FROM {table} WHERE character_id = $character;", ("$character", characterId));
        }

        foreach (var colony in colonies)
        {
            SaveColony(connection, characterId, readAt, colony);
        }

        transaction.Commit();
    }

    public IReadOnlyList<Colony> All()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        var pins = ReadPins(connection);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT character_id, planet_id, solar_system_id, planet_type, upgrade_level, last_update, cycles_known FROM colonies ORDER BY character_id, planet_id;";
        using var reader = command.ExecuteReader();
        var colonies = new List<Colony>();

        while (reader.Read())
        {
            var key = (reader.GetString(0), reader.GetInt64(1));
            colonies.Add(new Colony(
                long.Parse(key.Item1, CultureInfo.InvariantCulture), key.Item2, reader.GetInt64(2), reader.GetString(3), reader.GetInt32(4),
                StoredValues.ParseDate(reader.GetString(5)), pins.GetValueOrDefault(key, []))
            {
                CyclesKnown = reader.GetInt64(6) == 1,
            });
        }

        return colonies;
    }

    /// <summary>
    /// Item types in the character's colonies (extracted products, stored goods and what the factories make and use),
    /// so names and prices can be looked up.
    /// </summary>
    public IReadOnlyList<int> TypesOf(string characterId)
    {
        var id = long.Parse(characterId, CultureInfo.InvariantCulture);
        var recipes = schematics?.Current ?? new Dictionary<int, PlanetSchematic>();

        return All().Where(colony => colony.CharacterId == id)
            .SelectMany(colony => colony.Pins)
            .SelectMany(pin => TypesOf(pin, recipes))
            .Distinct()
            .ToList();
    }

    private static IEnumerable<int> TypesOf(ColonyPin pin, IReadOnlyDictionary<int, PlanetSchematic> recipes)
    {
        var own = pin.Contents.Select(content => content.TypeId).Concat(pin.ProductTypeId is { } product ? [product] : []);

        return pin.SchematicId is { } id && recipes.TryGetValue(id, out var schematic)
            ? own.Append(schematic.Output.TypeId).Concat(schematic.Inputs.Select(input => input.TypeId))
            : own;
    }

    public IReadOnlyList<long> LocationsOf(string characterId)
    {
        var id = long.Parse(characterId, CultureInfo.InvariantCulture);

        return All().Where(colony => colony.CharacterId == id).SelectMany(colony => new[] { colony.PlanetId, colony.SolarSystemId }).ToList();
    }

    private static void SaveColony(SqliteConnection connection, string characterId, DateTimeOffset readAt, Colony colony)
    {
        Execute(connection, """
            INSERT INTO colonies (character_id, planet_id, solar_system_id, planet_type, upgrade_level, last_update, read_at, cycles_known)
            VALUES ($character, $planet, $system, $type, $level, $update, $read, 1);
            """,
            ("$character", characterId), ("$planet", colony.PlanetId), ("$system", colony.SolarSystemId), ("$type", colony.PlanetType),
            ("$level", colony.UpgradeLevel), ("$update", StoredValues.Format(colony.LastUpdate)), ("$read", StoredValues.Format(readAt)));

        foreach (var pin in colony.Pins)
        {
            Execute(connection, """
                INSERT INTO colony_pins (character_id, planet_id, pin_id, type_id, product_type_id, schematic_id, expiry_time,
                    last_cycle_start, extractor_cycle_seconds, extractor_quantity)
                VALUES ($character, $planet, $pin, $type, $product, $schematic, $expiry, $cycle, $seconds, $quantity);
                """,
                ("$character", characterId), ("$planet", colony.PlanetId), ("$pin", pin.PinId), ("$type", pin.TypeId),
                ("$product", pin.ProductTypeId), ("$schematic", pin.SchematicId), ("$expiry", pin.ExpiryTime is { } expiry ? StoredValues.Format(expiry) : null),
                ("$cycle", pin.LastCycleStart is { } cycle ? StoredValues.Format(cycle) : null),
                ("$seconds", pin.Extraction is { } rate ? (long)rate.CycleTime.TotalSeconds : null), ("$quantity", pin.Extraction?.QuantityPerCycle));

            foreach (var content in pin.Contents.GroupBy(content => content.TypeId))
            {
                Execute(connection, """
                    INSERT INTO colony_contents (character_id, planet_id, pin_id, type_id, amount)
                    VALUES ($character, $planet, $pin, $type, $amount);
                    """,
                    ("$character", characterId), ("$planet", colony.PlanetId), ("$pin", pin.PinId), ("$type", content.Key), ("$amount", content.Sum(item => item.Amount)));
            }
        }
    }

    private static Dictionary<(string, long), List<ColonyPin>> ReadPins(SqliteConnection connection)
    {
        var contents = ReadContents(connection);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT character_id, planet_id, pin_id, type_id, product_type_id, schematic_id, expiry_time, last_cycle_start, extractor_cycle_seconds, extractor_quantity
            FROM colony_pins ORDER BY pin_id;
            """;
        using var reader = command.ExecuteReader();
        var pins = new Dictionary<(string, long), List<ColonyPin>>();

        while (reader.Read())
        {
            var key = (reader.GetString(0), reader.GetInt64(1));
            var pinId = reader.GetInt64(2);
            var pin = new ColonyPin(
                pinId, reader.GetInt32(3), reader.IsDBNull(4) ? null : reader.GetInt32(4), reader.IsDBNull(5) ? null : reader.GetInt32(5),
                reader.IsDBNull(6) ? null : StoredValues.ParseDate(reader.GetString(6)), contents.GetValueOrDefault((key.Item1, key.Item2, pinId), []))
            {
                LastCycleStart = reader.IsDBNull(7) ? null : StoredValues.ParseDate(reader.GetString(7)),
                Extraction = reader.IsDBNull(8) || reader.IsDBNull(9) ? null : new ExtractorRate(TimeSpan.FromSeconds(reader.GetInt64(8)), reader.GetInt64(9)),
            };

            if (!pins.TryGetValue(key, out var list))
            {
                list = [];
                pins[key] = list;
            }

            list.Add(pin);
        }

        return pins;
    }

    private static Dictionary<(string, long, long), List<PinContent>> ReadContents(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT character_id, planet_id, pin_id, type_id, amount FROM colony_contents;";
        using var reader = command.ExecuteReader();
        var contents = new Dictionary<(string, long, long), List<PinContent>>();

        while (reader.Read())
        {
            var key = (reader.GetString(0), reader.GetInt64(1), reader.GetInt64(2));

            if (!contents.TryGetValue(key, out var list))
            {
                list = [];
                contents[key] = list;
            }

            list.Add(new PinContent(reader.GetInt32(3), reader.GetInt64(4)));
        }

        return contents;
    }

    private static void Execute(SqliteConnection connection, string sql, params (string Name, object? Value)[] parameters)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;

        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        }

        command.ExecuteNonQuery();
    }
}
