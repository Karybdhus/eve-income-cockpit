namespace EveIncomeCockpit.Infrastructure.Storage;

/// <summary>
/// Resolves and validates where the local database file lives.
/// Network paths are refused because SQLite locking is unreliable on network shares.
/// </summary>
public static class DatabasePath
{
    /// <summary>
    /// The data has its own folder: the installer owns the application folder and removes it when the app
    /// is uninstalled, which must never take the user's data with it.
    /// </summary>
    public const string DataFolderName = "EveIncomeCockpitData";

    /// <summary>Where versions up to 0.1.1 kept the database: inside the installer's application folder.</summary>
    public const string LegacyFolderName = "EveIncomeCockpit";

    public const string DatabaseFileName = "cockpit.sqlite";

    /// <summary>The one data folder of the app, the same for every installation and for local builds.</summary>
    public static string Default()
    {
        return Path.Combine(LocalApplicationData(), DataFolderName, DatabaseFileName);
    }

    public static string LegacyFolder()
    {
        return Path.Combine(LocalApplicationData(), LegacyFolderName);
    }

    /// <summary>
    /// The old database if it is still there, which happens only when the move was refused because both places
    /// held a database. Shown to the user so that two diverging databases are noticed instead of silently split.
    /// </summary>
    public static string? LeftoverLegacyDatabase()
    {
        var path = Path.Combine(LegacyFolder(), DatabaseFileName);

        return File.Exists(path) ? path : null;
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

    private static string LocalApplicationData()
    {
        return Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    }

    private static bool IsNetworkPath(string path)
    {
        return path.StartsWith(@"\\", StringComparison.Ordinal) || path.StartsWith("//", StringComparison.Ordinal);
    }
}
