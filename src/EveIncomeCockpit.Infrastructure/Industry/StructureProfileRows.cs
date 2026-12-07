using System.Globalization;

using EveIncomeCockpit.Core.Industry;
using EveIncomeCockpit.Infrastructure.Storage;

using Microsoft.Data.Sqlite;

namespace EveIncomeCockpit.Infrastructure.Industry;

/// <summary>
/// Reads and writes rows of the structure_profiles table. Product types are stored as a comma list.
/// </summary>
internal static class StructureProfileRows
{
    public static void AddParameters(SqliteCommand command, StructureProfile profile)
    {
        var parameters = command.Parameters;
        parameters.AddWithValue("$profile", profile.ProfileId);
        parameters.AddWithValue("$revision", profile.Revision);
        parameters.AddWithValue("$name", profile.Name);
        parameters.AddWithValue("$facility", profile.FacilityId is { } facility ? facility : DBNull.Value);
        parameters.AddWithValue("$factor", profile.MaterialFactor is { } factor ? StoredValues.Format(factor) : DBNull.Value);
        parameters.AddWithValue("$products", string.Join(',', profile.ProductTypeIds.Select(id => id.ToString(CultureInfo.InvariantCulture))));
        parameters.AddWithValue("$automatic", profile.Automatic ? 1 : 0);
        parameters.AddWithValue("$archived", profile.Archived ? 1 : 0);
        parameters.AddWithValue("$from", StoredValues.Format(profile.ValidFrom));
        parameters.AddWithValue("$saved", StoredValues.Format(profile.SavedAt));
        parameters.AddWithValue("$system", profile.Details.System);
        parameters.AddWithValue("$structureType", profile.Details.StructureType);
        parameters.AddWithValue("$rigs", profile.Details.Rigs);
        parameters.AddWithValue("$note", profile.Details.Note);
        parameters.AddWithValue("$rig", (int)profile.Rig);
    }

    public static List<StructureProfile> ReadAll(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT profile_id, revision, name, facility_id, material_factor, product_type_ids, automatic, archived, valid_from, saved_at,
                system, structure_type, rigs, note, rig_tier
            FROM structure_profiles ORDER BY profile_id, revision;
            """;
        using var reader = command.ExecuteReader();
        var profiles = new List<StructureProfile>();

        while (reader.Read())
        {
            profiles.Add(Read(reader));
        }

        return profiles;
    }

    private static StructureProfile Read(SqliteDataReader reader)
    {
        var products = reader.GetString(5).Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(id => int.Parse(id, CultureInfo.InvariantCulture))
            .ToList();

        return new StructureProfile(reader.GetString(0), reader.GetInt32(1), reader.GetString(2), reader.IsDBNull(3) ? null : reader.GetInt64(3),
            reader.IsDBNull(4) ? null : StoredValues.ParseDecimal(reader.GetString(4)), products,
            StoredValues.ParseDate(reader.GetString(8)), StoredValues.ParseDate(reader.GetString(9)))
        {
            Automatic = reader.GetInt64(6) == 1,
            Archived = reader.GetInt64(7) == 1,
            Details = new StructureDetails(reader.GetString(10), reader.GetString(11), reader.GetString(12), reader.GetString(13)),
            Rig = (RigTier)reader.GetInt32(14),
        };
    }
}
