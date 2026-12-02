namespace EveIncomeCockpit.Infrastructure.Storage;

/// <summary>
/// Resolves and validates where the local database file lives.
/// Network paths are refused because SQLite locking is unreliable on network shares.
/// </summary>
public static class DatabasePath
{
    private const string ApplicationFolder = "EveIncomeCockpit";
    private const string DatabaseFileName = "cockpit.sqlite";

    /// <summary>Optional user environment variable that moves the data folder out of the default location.</summary>
    public const string DataFolderVariable = "EVE_INCOME_COCKPIT_DATA";

    /// <summary>
    /// The data folder from <see cref="DataFolderVariable"/> if set, otherwise the per-user application data
    /// folder. A custom folder lets other local tools read the database; it must stay a local, absolute path.
    /// </summary>
    public static string Default()
    {
        return Resolve(Environment.GetEnvironmentVariable(DataFolderVariable));
    }

    public static string Resolve(string? customFolder)
    {
        if (!string.IsNullOrWhiteSpace(customFolder))
        {
            return Validate(Path.Combine(customFolder.Trim(), DatabaseFileName));
        }

        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        return Path.Combine(localAppData, ApplicationFolder, DatabaseFileName);
    }

    public static string Validate(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || path.Contains('\0', StringComparison.Ordinal))
        {
            throw new ArgumentException("Database path must not be empty.", nameof(path));
        }

        if (!Path.IsPathFullyQualified(path))
        {
            throw new ArgumentException("Database path must be absolute.", nameof(path));
        }

        if (IsNetworkPath(path))
        {
            throw new ArgumentException("Database path must not be a network path.", nameof(path));
        }

        return Path.GetFullPath(path);
    }

    private static bool IsNetworkPath(string path)
    {
        return path.StartsWith(@"\\", StringComparison.Ordinal) || path.StartsWith("//", StringComparison.Ordinal);
    }
}
