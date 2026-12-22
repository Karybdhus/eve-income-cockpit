using Microsoft.Data.Sqlite;

namespace EveIncomeCockpit.Infrastructure.Storage;

/// <summary>Copies and swaps whole database files while nothing holds the target open.</summary>
internal static class DatabaseFiles
{
    // Through SQLite's backup API, so content still in the source's write-ahead log comes along.
    public static void CopyConsistent(string sourcePath, string targetPath)
    {
        using var source = SqliteConnections.OpenReadOnly(sourcePath);
        using var target = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = targetPath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Pooling = false,
        }.ToString());

        target.Open();
        source.BackupDatabase(target);
    }

    // The side files belong to the old database; left behind, SQLite would replay them into the new one.
    public static void Replace(string databasePath, string staged)
    {
        File.Delete(databasePath + "-wal");
        File.Delete(databasePath + "-shm");
        File.Move(staged, databasePath, overwrite: true);
    }
}
