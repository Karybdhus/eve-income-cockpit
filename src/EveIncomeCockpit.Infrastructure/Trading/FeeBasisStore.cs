using System.Globalization;

using EveIncomeCockpit.Core.Trading;
using EveIncomeCockpit.Infrastructure.Storage;

using Microsoft.Data.Sqlite;

namespace EveIncomeCockpit.Infrastructure.Trading;

/// <summary>
/// Today's fee basis per character and the owners of NPC stations. Skills and standings of a character are
/// replaced together, so a stored basis is always one complete reading.
/// </summary>
public sealed class FeeBasisStore(string databasePath, TimeProvider clock)
{
    public void Save(string characterId, int brokerRelations, int advancedBrokerRelations, int accounting, IReadOnlyDictionary<long, decimal> standings)
    {
        ArgumentNullException.ThrowIfNull(standings);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var transaction = connection.BeginTransaction();

        Execute(connection, "DELETE FROM npc_standings WHERE character_id = $character;", ("$character", characterId));

        foreach (var (fromId, standing) in standings)
        {
            Execute(connection, "INSERT INTO npc_standings VALUES ($character, $from, $standing);",
                ("$character", characterId), ("$from", fromId), ("$standing", StoredValues.Format(standing)));
        }

        Execute(connection, "INSERT OR REPLACE INTO fee_basis VALUES ($character, $broker, $advanced, $accounting, $read);",
            ("$character", characterId), ("$broker", brokerRelations), ("$advanced", advancedBrokerRelations), ("$accounting", accounting),
            ("$read", StoredValues.Format(clock.GetUtcNow())));

        transaction.Commit();
    }

    /// <summary>The fee basis of every character that has one.</summary>
    public IReadOnlyDictionary<long, FeeBasis> All()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        var standings = Standings(connection);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT character_id, broker_relations, advanced_broker_relations, accounting FROM fee_basis;";
        using var reader = command.ExecuteReader();
        var bases = new Dictionary<long, FeeBasis>();

        while (reader.Read())
        {
            var characterId = long.Parse(reader.GetString(0), CultureInfo.InvariantCulture);
            bases[characterId] = new FeeBasis(reader.GetInt32(1), reader.GetInt32(2), reader.GetInt32(3),
                standings.GetValueOrDefault(characterId) ?? new Dictionary<long, decimal>());
        }

        return bases;
    }

    public void SaveStationOwner(StationOwner owner)
    {
        ArgumentNullException.ThrowIfNull(owner);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        Execute(connection, "INSERT OR REPLACE INTO station_owners VALUES ($station, $corporation, $faction);",
            ("$station", owner.StationId), ("$corporation", owner.CorporationId), ("$faction", (object?)owner.FactionId ?? DBNull.Value));
    }

    public IReadOnlyDictionary<long, StationOwner> StationOwners()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT station_id, corporation_id, faction_id FROM station_owners;";
        using var reader = command.ExecuteReader();
        var owners = new Dictionary<long, StationOwner>();

        while (reader.Read())
        {
            var owner = new StationOwner(reader.GetInt64(0), reader.GetInt64(1), reader.IsDBNull(2) ? null : reader.GetInt64(2));
            owners[owner.StationId] = owner;
        }

        return owners;
    }

    private static Dictionary<long, Dictionary<long, decimal>> Standings(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT character_id, from_id, standing FROM npc_standings;";
        using var reader = command.ExecuteReader();
        var standings = new Dictionary<long, Dictionary<long, decimal>>();

        while (reader.Read())
        {
            var characterId = long.Parse(reader.GetString(0), CultureInfo.InvariantCulture);

            if (!standings.TryGetValue(characterId, out var ofCharacter))
            {
                ofCharacter = [];
                standings[characterId] = ofCharacter;
            }

            ofCharacter[reader.GetInt64(1)] = StoredValues.ParseDecimal(reader.GetString(2));
        }

        return standings;
    }

    private static void Execute(SqliteConnection connection, string sql, params (string Name, object Value)[] parameters)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;

        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        command.ExecuteNonQuery();
    }
}
