using EveIncomeCockpit.Infrastructure.Editions;

namespace EveIncomeCockpit.Infrastructure.Storage;

/// <summary>
/// Resolves and validates where the local database file lives.
/// Network paths are refused because SQLite locking is unreliable on network shares.
/// The data has its own folder: the installer owns the application folder and removes it when the app
/// is uninstalled, which must never take the user's data with it.
/// </summary>
public static class DatabasePath
{
    /// <summary>Where versions up to 0.1.1 kept the database: inside the installer's application folder.</summary>
    public const string LegacyFolderName = "EveIncomeCockpit";

    public const string DatabaseFileName = "cockpit.sqlite";

    /// <summary>The database of the running app.</summary>
    public static string Default()
    {
        return For(AppEdition.Current);
    }

    /// <summary>Each edition has one data folder, the same for every installation of it.</summary>
    public static string For(AppEdition edition)
    {
        ArgumentNullException.ThrowIfNull(edition);

        return Path.Combine(LocalApplicationData(), edition.DataFolderName, DatabaseFileName);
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
        // The old folder belongs to the released app; the test app never had data there.
        if (AppEdition.Current.IsTest)
        {
            return null;
        }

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
