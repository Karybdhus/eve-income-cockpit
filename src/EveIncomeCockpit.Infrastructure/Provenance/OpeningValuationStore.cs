using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Infrastructure.Storage;

namespace EveIncomeCockpit.Infrastructure.Provenance;

/// <summary>
/// The frozen value per unit of each opening-stock item type. A type is valued the first time a price is known
/// and never again, so later market moves become profit or loss of the sale, not a changed opening value.
/// </summary>
public sealed class OpeningValuationStore(string databasePath)
{
    public IReadOnlyDictionary<int, decimal> Values()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT type_id, unit_price FROM opening_valuations;";
        using var reader = command.ExecuteReader();
        var values = new Dictionary<int, decimal>();

        while (reader.Read())
        {
            values[reader.GetInt32(0)] = StoredValues.ParseDecimal(reader.GetString(1));
        }

        return values;
    }

    /// <summary>Stores a value for every given type that has none yet; existing values stay untouched.</summary>
    public void Freeze(IEnumerable<UnitPrice> prices, DateTimeOffset valuedAt)
    {
        ArgumentNullException.ThrowIfNull(prices);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var transaction = connection.BeginTransaction();

        foreach (var price in prices)
        {
            using var command = connection.CreateCommand();
            command.CommandText = "INSERT OR IGNORE INTO opening_valuations VALUES ($type, $price, $source, $at);";
            command.Parameters.AddWithValue("$type", price.TypeId);
            command.Parameters.AddWithValue("$price", StoredValues.Format(price.Price));
            command.Parameters.AddWithValue("$source", price.Source.ToString());
            command.Parameters.AddWithValue("$at", StoredValues.Format(valuedAt));
            command.ExecuteNonQuery();
        }

        transaction.Commit();
    }
}
