using System.Globalization;

using Microsoft.Data.Sqlite;

namespace EveIncomeCockpit.Infrastructure.Storage;

/// <summary>
/// Reads and writes the schema version kept in SQLite's <c>user_version</c> header field.
/// </summary>
public static class SchemaVersion
{
    public static int Read(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA user_version;";

        return Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    public static void Write(SqliteConnection connection, SqliteTransaction transaction, int version)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(version);

        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        // PRAGMA does not accept parameters; the value is a validated integer.
        command.CommandText = "PRAGMA user_version = " + version.ToString(CultureInfo.InvariantCulture) + ";";
        command.ExecuteNonQuery();
    }
}
