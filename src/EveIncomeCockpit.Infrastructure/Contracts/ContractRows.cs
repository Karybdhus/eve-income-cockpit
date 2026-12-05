using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Infrastructure.Storage;

using Microsoft.Data.Sqlite;

namespace EveIncomeCockpit.Infrastructure.Contracts;

/// <summary>
/// Row mapping of the contract tables, kept apart from the store's queries.
/// </summary>
internal static class ContractRows
{
    private const string Columns = """
        contract_id, type, status, issuer_id, issuer_corporation_id, assignee_id, acceptor_id, for_corporation,
        price, reward, collateral, date_issued, date_expired, date_completed, start_location_id, title
        """;

    public static void Upsert(SqliteConnection connection, Contract contract)
    {
        Write(connection, contract, "REPLACE");
    }

    /// <summary>Stores the contract only when it is unknown; returns whether it was new.</summary>
    public static bool InsertIfMissing(SqliteConnection connection, Contract contract)
    {
        return Write(connection, contract, "IGNORE") > 0;
    }

    /// <summary>Whether the contract items were read, as "loaded" or "unavailable", or null if never.</summary>
    public static string? ItemReadState(SqliteConnection connection, long contractId)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT state FROM contract_item_reads WHERE contract_id = $contract;";
        command.Parameters.AddWithValue("$contract", contractId);

        return command.ExecuteScalar() as string;
    }

    private static int Write(SqliteConnection connection, Contract contract, string onConflict)
    {
        using var command = connection.CreateCommand();
        command.CommandText = $"""
            INSERT OR {onConflict} INTO contracts ({Columns})
            VALUES ($id, $type, $status, $issuer, $issuerCorp, $assignee, $acceptor, $forCorp,
                    $price, $reward, $collateral, $issued, $expired, $completed, $start, $title);
            """;
        command.Parameters.AddWithValue("$id", contract.ContractId);
        command.Parameters.AddWithValue("$type", ContractCodes.Code(contract.Type));
        command.Parameters.AddWithValue("$status", ContractCodes.Code(contract.Status));
        command.Parameters.AddWithValue("$issuer", contract.IssuerId);
        command.Parameters.AddWithValue("$issuerCorp", contract.IssuerCorporationId);
        command.Parameters.AddWithValue("$assignee", contract.AssigneeId);
        command.Parameters.AddWithValue("$acceptor", contract.AcceptorId);
        command.Parameters.AddWithValue("$forCorp", contract.ForCorporation ? 1 : 0);
        command.Parameters.AddWithValue("$price", Optional(contract.Price));
        command.Parameters.AddWithValue("$reward", Optional(contract.Reward));
        command.Parameters.AddWithValue("$collateral", Optional(contract.Collateral));
        command.Parameters.AddWithValue("$issued", StoredValues.Format(contract.DateIssued));
        command.Parameters.AddWithValue("$expired", StoredValues.Format(contract.DateExpired));
        command.Parameters.AddWithValue("$completed", contract.DateCompleted is { } completed ? StoredValues.Format(completed) : DBNull.Value);
        command.Parameters.AddWithValue("$start", contract.StartLocationId is { } start ? start : DBNull.Value);
        command.Parameters.AddWithValue("$title", contract.Title);

        return command.ExecuteNonQuery();
    }

    public static void Observe(SqliteConnection connection, string characterId, long contractId, DateTimeOffset seenAt)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO contract_observers VALUES ($character, $contract, $seen)
            ON CONFLICT (character_id, contract_id) DO UPDATE SET last_seen_at = MAX(last_seen_at, excluded.last_seen_at);
            """;
        command.Parameters.AddWithValue("$character", characterId);
        command.Parameters.AddWithValue("$contract", contractId);
        command.Parameters.AddWithValue("$seen", StoredValues.Format(seenAt));
        command.ExecuteNonQuery();
    }

    public static void InsertItem(SqliteConnection connection, long contractId, ContractItem item)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT OR REPLACE INTO contract_items VALUES ($contract, $record, $type, $quantity, $included);";
        command.Parameters.AddWithValue("$contract", contractId);
        command.Parameters.AddWithValue("$record", item.RecordId);
        command.Parameters.AddWithValue("$type", item.TypeId);
        command.Parameters.AddWithValue("$quantity", item.Quantity);
        command.Parameters.AddWithValue("$included", item.IsIncluded ? 1 : 0);
        command.ExecuteNonQuery();
    }

    public static void RecordRead(SqliteConnection connection, long contractId, string state, DateTimeOffset readAt)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT OR REPLACE INTO contract_item_reads
            SELECT contract_id, $state, status, $read FROM contracts WHERE contract_id = $contract;
            """;
        command.Parameters.AddWithValue("$contract", contractId);
        command.Parameters.AddWithValue("$state", state);
        command.Parameters.AddWithValue("$read", StoredValues.Format(readAt));
        command.ExecuteNonQuery();
    }

    public static List<Contract> Contracts(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {Columns} FROM contracts ORDER BY date_issued DESC, contract_id DESC;";
        using var reader = command.ExecuteReader();
        var contracts = new List<Contract>();

        while (reader.Read())
        {
            contracts.Add(Read(reader));
        }

        return contracts;
    }

    public static Dictionary<long, List<ContractItem>> LoadedItems(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT r.contract_id, i.record_id, i.type_id, i.quantity, i.is_included
            FROM contract_item_reads r LEFT JOIN contract_items i ON i.contract_id = r.contract_id
            WHERE r.state = 'loaded' ORDER BY r.contract_id, i.record_id;
            """;
        using var reader = command.ExecuteReader();
        var items = new Dictionary<long, List<ContractItem>>();

        while (reader.Read())
        {
            var contractId = reader.GetInt64(0);

            if (!items.TryGetValue(contractId, out var list))
            {
                list = [];
                items[contractId] = list;
            }

            if (!reader.IsDBNull(1))
            {
                list.Add(new ContractItem(reader.GetInt64(1), reader.GetInt32(2), reader.GetInt64(3), reader.GetInt64(4) == 1));
            }
        }

        return items;
    }

    private static Contract Read(SqliteDataReader reader)
    {
        return new Contract(reader.GetInt64(0), ContractCodes.ParseType(reader.GetString(1)), ContractCodes.ParseStatus(reader.GetString(2)),
            reader.GetInt64(3), reader.GetInt64(4), reader.GetInt64(5), reader.GetInt64(6), reader.GetInt64(7) == 1,
            OptionalDecimal(reader, 8), OptionalDecimal(reader, 9), OptionalDecimal(reader, 10),
            StoredValues.ParseDate(reader.GetString(11)), StoredValues.ParseDate(reader.GetString(12)),
            reader.IsDBNull(13) ? null : StoredValues.ParseDate(reader.GetString(13)),
            reader.IsDBNull(14) ? null : reader.GetInt64(14), reader.GetString(15));
    }

    private static object Optional(decimal? value)
    {
        return value is { } known ? StoredValues.Format(known) : DBNull.Value;
    }

    private static decimal? OptionalDecimal(SqliteDataReader reader, int ordinal)
    {
        return reader.IsDBNull(ordinal) ? null : StoredValues.ParseDecimal(reader.GetString(ordinal));
    }
}
