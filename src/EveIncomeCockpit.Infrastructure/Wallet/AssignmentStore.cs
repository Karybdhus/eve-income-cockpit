using System.Globalization;

using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Infrastructure.Storage;

namespace EveIncomeCockpit.Infrastructure.Wallet;

/// <summary>
/// The user's decisions about journal entries. Kept apart from the imported journal, so a sync never
/// overwrites them and removing one restores the automatic classification.
/// </summary>
public sealed class AssignmentStore(string databasePath, TimeProvider clock)
{
    public IReadOnlyDictionary<(long CharacterId, long RefId), ManualAssignment> All()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT character_id, ref_id, kind, category FROM journal_assignments;";

        using var reader = command.ExecuteReader();
        var assignments = new Dictionary<(long, long), ManualAssignment>();

        while (reader.Read())
        {
            if (Read(reader.GetString(2), reader.IsDBNull(3) ? null : reader.GetString(3)) is { } assignment)
            {
                var characterId = long.Parse(reader.GetString(0), CultureInfo.InvariantCulture);
                assignments[(characterId, reader.GetInt64(1))] = assignment;
            }
        }

        return assignments;
    }

    public void Assign(long characterId, long refId, ManualAssignment assignment)
    {
        ArgumentNullException.ThrowIfNull(assignment);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO journal_assignments VALUES ($character, $ref, $kind, $category, $now)
            ON CONFLICT (character_id, ref_id) DO UPDATE SET
                kind = excluded.kind, category = excluded.category, assigned_at = excluded.assigned_at;
            """;
        command.Parameters.AddWithValue("$character", characterId.ToString(CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$ref", refId);
        command.Parameters.AddWithValue("$kind", assignment.Kind.ToString());
        command.Parameters.AddWithValue("$category", assignment.Category is { } category ? category.ToString() : DBNull.Value);
        command.Parameters.AddWithValue("$now", clock.GetUtcNow().ToString("O", CultureInfo.InvariantCulture));
        command.ExecuteNonQuery();
    }

    public void Remove(long characterId, long refId)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM journal_assignments WHERE character_id = $character AND ref_id = $ref;";
        command.Parameters.AddWithValue("$character", characterId.ToString(CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$ref", refId);
        command.ExecuteNonQuery();
    }

    // Unknown values from a newer version are skipped instead of guessed.
    private static ManualAssignment? Read(string kind, string? category)
    {
        if (!Enum.TryParse<AssignmentKind>(kind, out var parsedKind))
        {
            return null;
        }

        if (parsedKind == AssignmentKind.EscalationSale)
        {
            return ManualAssignment.EscalationSale();
        }

        if (parsedKind != AssignmentKind.Income)
        {
            return ManualAssignment.NotIncome(parsedKind);
        }

        return Enum.TryParse<IncomeCategory>(category, out var parsedCategory) ? ManualAssignment.AsIncome(parsedCategory) : null;
    }
}
