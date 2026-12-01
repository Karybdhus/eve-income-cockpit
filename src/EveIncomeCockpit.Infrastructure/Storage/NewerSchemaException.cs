namespace EveIncomeCockpit.Infrastructure.Storage;

/// <summary>
/// The database was written by a newer app version. It is left untouched.
/// </summary>
public sealed class NewerSchemaException(int databaseVersion, int supportedVersion)
    : Exception($"Database schema {databaseVersion} is newer than supported schema {supportedVersion}.")
{
    public int DatabaseVersion { get; } = databaseVersion;

    public int SupportedVersion { get; } = supportedVersion;
}
