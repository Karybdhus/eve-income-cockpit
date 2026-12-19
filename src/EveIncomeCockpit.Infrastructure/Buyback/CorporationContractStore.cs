using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Infrastructure.Contracts;
using EveIncomeCockpit.Infrastructure.Storage;

using Microsoft.Data.Sqlite;

namespace EveIncomeCockpit.Infrastructure.Buyback;

/// <summary>An item exchange a member sent to the corporation, with its items once they were read.</summary>
public sealed record CorporationContract(long CorporationId, Contract Contract, IReadOnlyList<ContractItem>? Items);

/// <summary>
/// The item exchanges members sent to the corporation, as a reader with a finance role saw them last. Kept apart from
/// the personal contracts, so they never count as anyone's income.
/// </summary>
public sealed class CorporationContractStore(string databasePath)
{
    private const string Loaded = "loaded";

    public void Save(long corporationId, IReadOnlyCollection<Contract> contracts, DateTimeOffset seenAt)
    {
        ArgumentNullException.ThrowIfNull(contracts);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var transaction = connection.BeginTransaction();

        foreach (var contract in contracts)
        {
            Upsert(connection, corporationId, contract, seenAt);
        }

        transaction.Commit();
    }

    /// <summary>Open contracts of the corporation whose items were never read, oldest first.</summary>
    public IReadOnlyList<long> ItemsToRead(long corporationId, int limit)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT contract_id FROM corporation_contracts
            WHERE corporation_id = $corporation AND items_state IS NULL AND status IN ('outstanding', 'in_progress')
            ORDER BY date_issued LIMIT $limit;
            """;
        command.Parameters.AddWithValue("$corporation", corporationId);
        command.Parameters.AddWithValue("$limit", limit);
        using var reader = command.ExecuteReader();
        var ids = new List<long>();

        while (reader.Read())
        {
            ids.Add(reader.GetInt64(0));
        }

        return ids;
    }

    public void SaveItems(long contractId, IReadOnlyCollection<ContractItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var transaction = connection.BeginTransaction();

        foreach (var item in items)
        {
            using var command = connection.CreateCommand();
            command.CommandText = "INSERT OR REPLACE INTO corporation_contract_items VALUES ($contract, $record, $type, $quantity, $included);";
            command.Parameters.AddWithValue("$contract", contractId);
            command.Parameters.AddWithValue("$record", item.RecordId);
            command.Parameters.AddWithValue("$type", item.TypeId);
            command.Parameters.AddWithValue("$quantity", item.Quantity);
            command.Parameters.AddWithValue("$included", item.IsIncluded ? 1 : 0);
            command.ExecuteNonQuery();
        }

        SetItemsState(connection, contractId, Loaded);
        transaction.Commit();
    }

    public void MarkItemsUnavailable(long contractId)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        SetItemsState(connection, contractId, "unavailable");
    }

    /// <summary>Offered types of open contracts: the ones the check values at Jita buy.</summary>
    public IReadOnlyList<int> OpenOfferedTypes()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT DISTINCT i.type_id FROM corporation_contract_items i
            JOIN corporation_contracts c ON c.contract_id = i.contract_id
            WHERE i.is_included = 1 AND c.status IN ('outstanding', 'in_progress');
            """;
        using var reader = command.ExecuteReader();
        var types = new List<int>();

        while (reader.Read())
        {
            types.Add(reader.GetInt32(0));
        }

        return types;
    }

    public IReadOnlyList<int> ItemTypes()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT DISTINCT type_id FROM corporation_contract_items;";
        using var reader = command.ExecuteReader();
        var types = new List<int>();

        while (reader.Read())
        {
            types.Add(reader.GetInt32(0));
        }

        return types;
    }

    /// <summary>Where the character's own corporation contracts start; only the issuer is sure to have docking access.</summary>
    public IEnumerable<long> StartsIssuedBy(string characterId)
    {
        var issuer = long.Parse(characterId, System.Globalization.CultureInfo.InvariantCulture);

        return All().Where(entry => entry.Contract.IssuerId == issuer).Select(entry => entry.Contract.StartLocationId).OfType<long>().Distinct();
    }

    public IReadOnlyList<CorporationContract> All()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        var items = Items(connection);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT contract_id, corporation_id, issuer_id, issuer_corporation_id, status, price, date_issued, date_expired, start_location_id, title, items_state
            FROM corporation_contracts;
            """;
        using var reader = command.ExecuteReader();
        var contracts = new List<CorporationContract>();

        while (reader.Read())
        {
            var contractId = reader.GetInt64(0);
            var loaded = !reader.IsDBNull(10) && reader.GetString(10) == Loaded;
            contracts.Add(new CorporationContract(reader.GetInt64(1), Read(reader), loaded ? items.GetValueOrDefault(contractId, []) : null));
        }

        return contracts;
    }

    private static void Upsert(SqliteConnection connection, long corporationId, Contract contract, DateTimeOffset seenAt)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO corporation_contracts VALUES ($id, $corporation, $issuer, $issuerCorp, $status, $price, $issued, $expired, $start, $title, $seen, NULL)
            ON CONFLICT (contract_id) DO UPDATE SET status = excluded.status, price = excluded.price, date_expired = excluded.date_expired,
                title = excluded.title, last_seen_at = excluded.last_seen_at;
            """;
        command.Parameters.AddWithValue("$id", contract.ContractId);
        command.Parameters.AddWithValue("$corporation", corporationId);
        command.Parameters.AddWithValue("$issuer", contract.IssuerId);
        command.Parameters.AddWithValue("$issuerCorp", contract.IssuerCorporationId);
        command.Parameters.AddWithValue("$status", ContractCodes.Code(contract.Status));
        command.Parameters.AddWithValue("$price", contract.Price is { } price ? StoredValues.Format(price) : DBNull.Value);
        command.Parameters.AddWithValue("$issued", StoredValues.Format(contract.DateIssued));
        command.Parameters.AddWithValue("$expired", StoredValues.Format(contract.DateExpired));
        command.Parameters.AddWithValue("$start", contract.StartLocationId is { } start ? start : DBNull.Value);
        command.Parameters.AddWithValue("$title", contract.Title);
        command.Parameters.AddWithValue("$seen", StoredValues.Format(seenAt));
        command.ExecuteNonQuery();
    }

    private static void SetItemsState(SqliteConnection connection, long contractId, string state)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE corporation_contracts SET items_state = $state WHERE contract_id = $contract;";
        command.Parameters.AddWithValue("$state", state);
        command.Parameters.AddWithValue("$contract", contractId);
        command.ExecuteNonQuery();
    }

    private static Dictionary<long, List<ContractItem>> Items(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT contract_id, record_id, type_id, quantity, is_included FROM corporation_contract_items;";
        using var reader = command.ExecuteReader();
        var items = new Dictionary<long, List<ContractItem>>();

        while (reader.Read())
        {
            var contractId = reader.GetInt64(0);

            if (!items.TryGetValue(contractId, out var list))
            {
                items[contractId] = list = [];
            }

            list.Add(new ContractItem(reader.GetInt64(1), reader.GetInt32(2), reader.GetInt64(3), reader.GetInt64(4) == 1));
        }

        return items;
    }

    // Only item exchanges to the corporation are kept, so type, assignee and the unused money fields are implied.
    private static Contract Read(SqliteDataReader reader)
    {
        return new Contract(reader.GetInt64(0), ContractType.ItemExchange, ContractCodes.ParseStatus(reader.GetString(4)), reader.GetInt64(2), reader.GetInt64(3),
            reader.GetInt64(1), 0, false, reader.IsDBNull(5) ? null : StoredValues.ParseDecimal(reader.GetString(5)), null, null,
            StoredValues.ParseDate(reader.GetString(6)), StoredValues.ParseDate(reader.GetString(7)), null,
            reader.IsDBNull(8) ? null : reader.GetInt64(8), reader.GetString(9));
    }
}
