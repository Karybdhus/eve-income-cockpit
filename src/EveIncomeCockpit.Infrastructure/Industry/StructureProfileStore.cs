using System.Globalization;

using EveIncomeCockpit.Core.Industry;
using EveIncomeCockpit.Infrastructure.Storage;

using Microsoft.Data.Sqlite;

namespace EveIncomeCockpit.Infrastructure.Industry;

/// <summary>
/// The user's production profiles. Nothing is ever overwritten: saving and archiving add a revision.
/// </summary>
public sealed class StructureProfileStore(string databasePath, TimeProvider clock)
{
    /// <summary>Saves a new profile (empty id) or a new revision of an existing one; returns the profile id.</summary>
    public string Save(StructureProfile draft)
    {
        ArgumentNullException.ThrowIfNull(draft);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        var profileId = draft.ProfileId.Length > 0 ? draft.ProfileId : Guid.NewGuid().ToString("N");
        var revision = NextRevision(connection, profileId);
        Insert(connection, draft with { ProfileId = profileId, Revision = revision, SavedAt = clock.GetUtcNow() });

        return profileId;
    }

    /// <summary>Ends the profile from now on; jobs that started before keep it.</summary>
    public void Archive(string profileId)
    {
        var current = Current().SingleOrDefault(profile => profile.ProfileId == profileId)
            ?? throw new InvalidOperationException("Unknown structure profile.");

        Save(current with { Archived = true, ValidFrom = clock.GetUtcNow() });
    }

    public IReadOnlyList<StructureProfile> Revisions()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);

        return StructureProfileRows.ReadAll(connection);
    }

    /// <summary>The newest revision of every profile that is not archived.</summary>
    public IReadOnlyList<StructureProfile> Current()
    {
        return Revisions()
            .GroupBy(profile => profile.ProfileId)
            .Select(profile => profile.MaxBy(revision => revision.Revision)!)
            .Where(profile => !profile.Archived)
            .OrderBy(profile => profile.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    private static int NextRevision(SqliteConnection connection, string profileId)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COALESCE(MAX(revision), 0) + 1 FROM structure_profiles WHERE profile_id = $profile;";
        command.Parameters.AddWithValue("$profile", profileId);

        return Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    private static void Insert(SqliteConnection connection, StructureProfile profile)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO structure_profiles VALUES ($profile, $revision, $name, $facility, $factor, $products, $automatic, $archived, $from, $saved,
                $system, $structureType, $rigs, $note, $rig);
            """;
        StructureProfileRows.AddParameters(command, profile);
        command.ExecuteNonQuery();
    }
}
