using System.Globalization;

using EveIncomeCockpit.Infrastructure.Storage;

namespace EveIncomeCockpit.Infrastructure.Esi;

/// <summary>
/// Persists local request blocks per rate key, so a restart does not reset a running pause.
/// A block only ever gets longer, never shorter.
/// </summary>
public sealed class EsiRateBlockStore(string databasePath)
{
    public DateTimeOffset? BlockedUntil(string rateKey)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT blocked_until FROM esi_rate_blocks WHERE rate_key = $key;";
        command.Parameters.AddWithValue("$key", rateKey);

        return command.ExecuteScalar() is string stored
            ? DateTimeOffset.Parse(stored, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind)
            : null;
    }

    /// <summary>The end of the longest running pause, if any.</summary>
    public DateTimeOffset? LatestBlock()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT MAX(blocked_until) FROM esi_rate_blocks;";

        return command.ExecuteScalar() is string stored
            ? DateTimeOffset.Parse(stored, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind)
            : null;
    }

    public void Block(string rateKey, DateTimeOffset until)
    {
        var current = BlockedUntil(rateKey);

        if (current is { } existing && existing >= until)
        {
            return;
        }

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO esi_rate_blocks VALUES ($key, $until)
            ON CONFLICT (rate_key) DO UPDATE SET blocked_until = excluded.blocked_until;
            """;
        command.Parameters.AddWithValue("$key", rateKey);
        command.Parameters.AddWithValue("$until", until.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture));
        command.ExecuteNonQuery();
    }
}
