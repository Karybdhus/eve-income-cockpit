using System.Globalization;

using EveIncomeCockpit.Core.Provenance;
using EveIncomeCockpit.Infrastructure.Storage;

namespace EveIncomeCockpit.Infrastructure.Provenance;

/// <summary>
/// Used-up units of watched types, each with the moment a scan first showed them missing. Records are only added.
/// Units used before tracking started are disposals too, but no consumption cost: their sale ids differ.
/// </summary>
public sealed class ConsumedGoodsStore(string databasePath)
{
    public void Add(IReadOnlyCollection<ConsumedUnits> consumed, DateTimeOffset detectedAt, bool beforeTracking = false)
    {
        ArgumentNullException.ThrowIfNull(consumed);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var transaction = connection.BeginTransaction();

        foreach (var units in consumed)
        {
            using var command = connection.CreateCommand();
            command.CommandText = """
                INSERT INTO consumed_goods (type_id, pool, quantity, detected_at, before_tracking)
                VALUES ($type, $pool, $quantity, $at, $before);
                """;
            command.Parameters.AddWithValue("$type", units.TypeId);
            command.Parameters.AddWithValue("$pool", units.Pool);
            command.Parameters.AddWithValue("$quantity", units.Quantity);
            command.Parameters.AddWithValue("$at", StoredValues.Format(detectedAt));
            command.Parameters.AddWithValue("$before", beforeTracking ? 1 : 0);
            command.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    /// <summary>Every record as a disposal for FIFO, in the pool whose lots were used up.</summary>
    public IReadOnlyList<Disposal> All()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT record_id, type_id, pool, quantity, detected_at, before_tracking FROM consumed_goods ORDER BY record_id;";
        using var reader = command.ExecuteReader();
        var disposals = new List<Disposal>();

        while (reader.Read())
        {
            disposals.Add(new Disposal(SaleId(reader.GetInt64(0), reader.GetInt64(5) == 1), reader.GetInt32(1), reader.GetInt64(3), StoredValues.ParseDate(reader.GetString(4)))
            {
                Pool = reader.GetString(2),
            });
        }

        return disposals;
    }

    public static bool IsConsumption(string saleId)
    {
        ArgumentNullException.ThrowIfNull(saleId);

        return saleId.StartsWith(Prefix, StringComparison.Ordinal);
    }

    private const string Prefix = "consumed:";
    private const string BeforeTrackingPrefix = "consumed-before-tracking:";

    private static string SaleId(long recordId, bool beforeTracking)
    {
        return (beforeTracking ? BeforeTrackingPrefix : Prefix) + recordId.ToString(CultureInfo.InvariantCulture);
    }
}
