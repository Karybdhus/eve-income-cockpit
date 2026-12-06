using EveIncomeCockpit.Core.Industry;
using EveIncomeCockpit.Infrastructure.Storage;

using Microsoft.Data.Sqlite;

namespace EveIncomeCockpit.Infrastructure.Industry;

/// <summary>
/// Reads and writes rows of the industry_jobs table.
/// </summary>
internal static class IndustryJobRows
{
    private const string Columns = """
        job_id, installer_id, activity_id, status, blueprint_id, blueprint_type_id, blueprint_location_id, facility_id, station_id,
        output_location_id, runs, licensed_runs, probability, product_type_id, cost, successful_runs, completed_character_id,
        start_date, end_date, duration, pause_date, completed_date, character_id
        """;

    public static void Upsert(SqliteConnection connection, string characterId, IndustryJob job, DateTimeOffset seenAt)
    {
        using var command = connection.CreateCommand();
        command.CommandText = $"""
            INSERT OR REPLACE INTO industry_jobs ({Columns}, last_seen) VALUES ($job, $installer, $activity, $status, $blueprint, $blueprintType,
                $blueprintLocation, $facility, $station, $output, $runs, $licensed, $probability, $product, $cost, $successful, $completedBy,
                $start, $end, $duration, $paused, $completed, $character, $seen);
            """;
        AddJob(command, job);
        command.Parameters.AddWithValue("$character", characterId);
        command.Parameters.AddWithValue("$seen", StoredValues.Format(seenAt));
        command.ExecuteNonQuery();
    }

    public static List<StoredIndustryJob> ReadAll(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {Columns} FROM industry_jobs ORDER BY start_date, job_id;";
        using var reader = command.ExecuteReader();
        var jobs = new List<StoredIndustryJob>();

        while (reader.Read())
        {
            jobs.Add(new StoredIndustryJob(reader.GetString(22), Read(reader)));
        }

        return jobs;
    }

    private static void AddJob(SqliteCommand command, IndustryJob job)
    {
        var parameters = command.Parameters;
        parameters.AddWithValue("$job", job.JobId);
        parameters.AddWithValue("$installer", job.InstallerId);
        parameters.AddWithValue("$activity", (int)job.Activity);
        parameters.AddWithValue("$status", IndustryJobCodes.Code(job.Status));
        parameters.AddWithValue("$blueprint", job.Blueprint.ItemId);
        parameters.AddWithValue("$blueprintType", job.Blueprint.TypeId);
        parameters.AddWithValue("$blueprintLocation", job.Blueprint.LocationId);
        parameters.AddWithValue("$facility", job.Place.FacilityId);
        parameters.AddWithValue("$station", job.Place.StationId);
        parameters.AddWithValue("$output", job.Place.OutputLocationId);
        parameters.AddWithValue("$runs", job.Runs);
        parameters.AddWithValue("$licensed", Optional(job.LicensedRuns));
        parameters.AddWithValue("$probability", Optional(job.Probability));
        parameters.AddWithValue("$product", Optional(job.ProductTypeId));
        parameters.AddWithValue("$cost", Optional(job.Cost));
        parameters.AddWithValue("$successful", Optional(job.SuccessfulRuns));
        parameters.AddWithValue("$completedBy", Optional(job.CompletedCharacterId));
        parameters.AddWithValue("$start", StoredValues.Format(job.Schedule.Start));
        parameters.AddWithValue("$end", StoredValues.Format(job.Schedule.End));
        parameters.AddWithValue("$duration", job.Schedule.DurationSeconds);
        parameters.AddWithValue("$paused", Optional(job.Schedule.Paused));
        parameters.AddWithValue("$completed", Optional(job.Schedule.Completed));
    }

    private static IndustryJob Read(SqliteDataReader reader)
    {
        var blueprint = new JobBlueprint(reader.GetInt64(4), reader.GetInt32(5), reader.GetInt64(6));
        var place = new JobPlace(reader.GetInt64(7), reader.GetInt64(8), reader.GetInt64(9));
        var schedule = new JobSchedule(StoredValues.ParseDate(reader.GetString(17)), StoredValues.ParseDate(reader.GetString(18)), reader.GetInt32(19))
        {
            Paused = OptionalDate(reader, 20),
            Completed = OptionalDate(reader, 21),
        };

        return new IndustryJob(reader.GetInt64(0), reader.GetInt64(1), (IndustryActivity)reader.GetInt32(2), IndustryJobCodes.ParseStatus(reader.GetString(3)),
            blueprint, place, reader.GetInt32(10), OptionalInt(reader, 13), OptionalDecimal(reader, 14), schedule)
        {
            LicensedRuns = OptionalInt(reader, 11),
            Probability = OptionalDecimal(reader, 12),
            SuccessfulRuns = OptionalInt(reader, 15),
            CompletedCharacterId = reader.IsDBNull(16) ? null : reader.GetInt64(16),
        };
    }

    private static object Optional(long? value)
    {
        return value is { } known ? known : DBNull.Value;
    }

    private static object Optional(decimal? value)
    {
        return value is { } known ? StoredValues.Format(known) : DBNull.Value;
    }

    private static object Optional(DateTimeOffset? value)
    {
        return value is { } known ? StoredValues.Format(known) : DBNull.Value;
    }

    private static int? OptionalInt(SqliteDataReader reader, int ordinal)
    {
        return reader.IsDBNull(ordinal) ? null : reader.GetInt32(ordinal);
    }

    private static decimal? OptionalDecimal(SqliteDataReader reader, int ordinal)
    {
        return reader.IsDBNull(ordinal) ? null : StoredValues.ParseDecimal(reader.GetString(ordinal));
    }

    private static DateTimeOffset? OptionalDate(SqliteDataReader reader, int ordinal)
    {
        return reader.IsDBNull(ordinal) ? null : StoredValues.ParseDate(reader.GetString(ordinal));
    }
}
