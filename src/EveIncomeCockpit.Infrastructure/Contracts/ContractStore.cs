using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Infrastructure.Storage;

using Microsoft.Data.Sqlite;

namespace EveIncomeCockpit.Infrastructure.Contracts;

/// <summary>
/// The local contract archive. ESI lists only recent contracts, so a contract once seen is kept; each read
/// updates it to the newest state. Items never change after a contract is created and are read only once.
/// </summary>
public sealed class ContractStore(string databasePath)
{
    public void SaveObserved(string characterId, DateTimeOffset seenAt, IReadOnlyCollection<Contract> contracts)
    {
        ArgumentNullException.ThrowIfNull(contracts);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var transaction = connection.BeginTransaction();

        foreach (var contract in contracts)
        {
            ContractRows.Upsert(connection, contract);
            ContractRows.Observe(connection, characterId, contract.ContractId, seenAt);
        }

        Confirm(connection, characterId, seenAt);
        transaction.Commit();
    }

    /// <summary>
    /// Adds contracts from an archive export without touching what ESI delivered: known contracts keep their stored
    /// state, items are added only where none were read or ESI no longer had them. The list is not marked as read.
    /// Returns how many contracts were new.
    /// </summary>
    public int ImportArchived(string characterId, IReadOnlyCollection<ArchivedContract> archived)
    {
        ArgumentNullException.ThrowIfNull(archived);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var transaction = connection.BeginTransaction();
        var added = 0;

        foreach (var (contract, items) in archived)
        {
            added += ContractRows.InsertIfMissing(connection, contract) ? 1 : 0;
            ContractRows.Observe(connection, characterId, contract.ContractId, contract.DateCompleted ?? contract.DateIssued);

            if (items is not null && ContractRows.ItemReadState(connection, contract.ContractId) is null or "unavailable")
            {
                SaveArchivedItems(connection, contract, items);
            }
        }

        transaction.Commit();

        return added;
    }

    /// <summary>When the character's contract list was last read successfully, or null if never.</summary>
    public DateTimeOffset? ConfirmedAt(string characterId)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT confirmed_at FROM contract_scans WHERE character_id = $character;";
        command.Parameters.AddWithValue("$character", characterId);

        return command.ExecuteScalar() is string confirmed ? StoredValues.ParseDate(confirmed) : null;
    }

    /// <summary>Oldest and newest issue date of the archive, or null while it is empty.</summary>
    public (DateTimeOffset Oldest, DateTimeOffset Newest)? IssuedRange()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT MIN(date_issued), MAX(date_issued) FROM contracts;";
        using var reader = command.ExecuteReader();

        return reader.Read() && !reader.IsDBNull(0)
            ? (StoredValues.ParseDate(reader.GetString(0)), StoredValues.ParseDate(reader.GetString(1)))
            : null;
    }

    /// <summary>Item contracts of the character whose items were never read: open ones first, newest first.</summary>
    public IReadOnlyList<long> ItemsToRead(string characterId, int limit)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT c.contract_id FROM contracts c
            JOIN contract_observers o ON o.contract_id = c.contract_id AND o.character_id = $character
            LEFT JOIN contract_item_reads r ON r.contract_id = c.contract_id
            WHERE r.contract_id IS NULL AND c.type IN ('item_exchange', 'auction')
            ORDER BY c.status IN ('outstanding', 'in_progress') DESC, c.date_issued DESC, c.contract_id DESC
            LIMIT $limit;
            """;
        command.Parameters.AddWithValue("$character", characterId);
        command.Parameters.AddWithValue("$limit", limit);
        using var reader = command.ExecuteReader();
        var ids = new List<long>();

        while (reader.Read())
        {
            ids.Add(reader.GetInt64(0));
        }

        return ids;
    }

    public void SaveItems(long contractId, DateTimeOffset readAt, IReadOnlyCollection<ContractItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var transaction = connection.BeginTransaction();

        foreach (var item in items)
        {
            ContractRows.InsertItem(connection, contractId, item);
        }

        ContractRows.RecordRead(connection, contractId, "loaded", readAt);
        transaction.Commit();
    }

    /// <summary>ESI no longer has the items (404): the contract keeps its header, its items stay unknown.</summary>
    public void MarkItemsUnavailable(long contractId, DateTimeOffset readAt)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        ContractRows.RecordRead(connection, contractId, "unavailable", readAt);
    }

    /// <summary>Item types in the contracts the character saw, so their names and groups can be looked up.</summary>
    /// <summary>Offered types of the character's open item exchanges to its own corporation: possible buybacks.</summary>
    public IReadOnlyList<int> OpenBuybackTypesOf(string characterId)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT DISTINCT i.type_id FROM contract_items i
            JOIN contract_observers o ON o.contract_id = i.contract_id AND o.character_id = $character
            JOIN contracts c ON c.contract_id = i.contract_id
            WHERE i.is_included = 1 AND c.type = 'item_exchange' AND c.status IN ('outstanding', 'in_progress')
              AND c.assignee_id = c.issuer_corporation_id AND c.for_corporation = 0;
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

    public IReadOnlyList<int> ItemTypesOf(string characterId)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT DISTINCT i.type_id FROM contract_items i
            JOIN contract_observers o ON o.contract_id = i.contract_id AND o.character_id = $character;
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

    /// <summary>Every stored contract with its items; items are null while unread or unavailable.</summary>
    public IReadOnlyList<(Contract Contract, IReadOnlyList<ContractItem>? Items)> All()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        var items = ContractRows.LoadedItems(connection);

        return ContractRows.Contracts(connection)
            .Select(contract => (contract, (IReadOnlyList<ContractItem>?)items.GetValueOrDefault(contract.ContractId)))
            .ToList();
    }

    /// <summary>Which own characters saw each contract.</summary>
    public IReadOnlyDictionary<long, IReadOnlyList<string>> Observers()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT contract_id, character_id FROM contract_observers ORDER BY character_id;";
        using var reader = command.ExecuteReader();
        var observers = new Dictionary<long, List<string>>();

        while (reader.Read())
        {
            var contractId = reader.GetInt64(0);

            if (!observers.TryGetValue(contractId, out var list))
            {
                list = [];
                observers[contractId] = list;
            }

            list.Add(reader.GetString(1));
        }

        return observers.ToDictionary(pair => pair.Key, pair => (IReadOnlyList<string>)pair.Value);
    }

    private static void SaveArchivedItems(SqliteConnection connection, Contract contract, IReadOnlyList<ContractItem> items)
    {
        foreach (var item in items)
        {
            ContractRows.InsertItem(connection, contract.ContractId, item);
        }

        ContractRows.RecordRead(connection, contract.ContractId, "loaded", contract.DateCompleted ?? contract.DateIssued);
    }

    private static void Confirm(SqliteConnection connection, string characterId, DateTimeOffset confirmedAt)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO contract_scans VALUES ($character, $confirmed)
            ON CONFLICT (character_id) DO UPDATE SET confirmed_at = MAX(confirmed_at, excluded.confirmed_at);
            """;
        command.Parameters.AddWithValue("$character", characterId);
        command.Parameters.AddWithValue("$confirmed", StoredValues.Format(confirmedAt));
        command.ExecuteNonQuery();
    }
}
