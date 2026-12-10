using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Infrastructure.Storage;

namespace EveIncomeCockpit.Infrastructure.Assets;

/// <summary>
/// The lowest public contract offer per owned blueprint original and research level, and when it was read.
/// A failed read keeps the last offers.
/// </summary>
public sealed class BlueprintOfferStore(string databasePath)
{
    public void Replace(DateTimeOffset readAt, IReadOnlyDictionary<BlueprintResearch, decimal> offers)
    {
        ArgumentNullException.ThrowIfNull(offers);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var transaction = connection.BeginTransaction();

        using (var clear = connection.CreateCommand())
        {
            clear.CommandText = "DELETE FROM blueprint_offers;";
            clear.ExecuteNonQuery();
        }

        foreach (var (research, price) in offers)
        {
            using var insert = connection.CreateCommand();
            insert.CommandText = "INSERT INTO blueprint_offers VALUES ($type, $me, $te, $price);";
            insert.Parameters.AddWithValue("$type", research.TypeId);
            insert.Parameters.AddWithValue("$me", research.MaterialEfficiency);
            insert.Parameters.AddWithValue("$te", research.TimeEfficiency);
            insert.Parameters.AddWithValue("$price", StoredValues.Format(price));
            insert.ExecuteNonQuery();
        }

        using (var read = connection.CreateCommand())
        {
            read.CommandText = "INSERT OR REPLACE INTO blueprint_offer_reads VALUES (1, $read);";
            read.Parameters.AddWithValue("$read", StoredValues.Format(readAt));
            read.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    /// <summary>When the offers were last read; null before the first read.</summary>
    public DateTimeOffset? LastRead()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT read_at FROM blueprint_offer_reads WHERE id = 1;";

        return command.ExecuteScalar() is string readAt ? StoredValues.ParseDate(readAt) : null;
    }

    /// <summary>Every blueprint original type any character owns; copies are never priced.</summary>
    public IReadOnlySet<int> OwnedOriginalTypes()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT DISTINCT type_id FROM blueprints WHERE quantity <> -2;";
        using var reader = command.ExecuteReader();
        var types = new HashSet<int>();

        while (reader.Read())
        {
            types.Add(reader.GetInt32(0));
        }

        return types;
    }

    /// <summary>
    /// The contract price of every owned blueprint original with an offer at exactly its research level, by item id.
    /// </summary>
    public IReadOnlyDictionary<long, UnitPrice> OwnedOriginalPrices()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT b.item_id, b.type_id, o.price
            FROM blueprints b
            JOIN blueprint_offers o
              ON o.type_id = b.type_id AND o.material_efficiency = b.material_efficiency AND o.time_efficiency = b.time_efficiency
            WHERE b.quantity <> -2;
            """;
        using var reader = command.ExecuteReader();
        var prices = new Dictionary<long, UnitPrice>();

        while (reader.Read())
        {
            var typeId = reader.GetInt32(1);
            prices[reader.GetInt64(0)] = new UnitPrice(typeId, StoredValues.ParseDecimal(reader.GetString(2)), PriceSource.ContractOffer);
        }

        return prices;
    }
}
