using EveIncomeCockpit.Core.Industry;
using EveIncomeCockpit.Infrastructure.Storage;

namespace EveIncomeCockpit.Infrastructure.Industry;

/// <summary>
/// The local job archive. ESI lists jobs only for about 30 days, so a job once seen is kept for good; each read
/// updates it to its newest state.
/// </summary>
public sealed class IndustryJobStore(string databasePath)
{
    public void SaveObserved(string characterId, DateTimeOffset seenAt, IReadOnlyCollection<IndustryJob> jobs)
    {
        ArgumentNullException.ThrowIfNull(jobs);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var transaction = connection.BeginTransaction();

        foreach (var job in jobs)
        {
            IndustryJobRows.Upsert(connection, characterId, job, seenAt);
        }

        transaction.Commit();
    }

    public IReadOnlyList<StoredIndustryJob> All()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);

        return IndustryJobRows.ReadAll(connection);
    }

    /// <summary>Blueprint and product types of the character's jobs, so names can be looked up.</summary>
    public IReadOnlyList<int> TypesOf(string characterId)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT blueprint_type_id FROM industry_jobs WHERE character_id = $character
            UNION SELECT product_type_id FROM industry_jobs WHERE character_id = $character AND product_type_id IS NOT NULL;
            """;
        command.Parameters.AddWithValue("$character", characterId);
        using var reader = command.ExecuteReader();
        var typeIds = new List<int>();

        while (reader.Read())
        {
            typeIds.Add(reader.GetInt32(0));
        }

        return typeIds;
    }
}

/// <summary>A job with the character whose job list it came from.</summary>
public sealed record StoredIndustryJob(string CharacterId, IndustryJob Job);
