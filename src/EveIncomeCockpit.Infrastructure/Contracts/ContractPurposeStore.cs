using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Infrastructure.Storage;

namespace EveIncomeCockpit.Infrastructure.Contracts;

/// <summary>
/// Purposes the user set by hand. A manual purpose wins over the automatic one and survives status changes;
/// clearing it returns the contract to the automatic purpose.
/// </summary>
public sealed class ContractPurposeStore(string databasePath, TimeProvider clock)
{
    public IReadOnlyDictionary<long, ContractPurpose> All()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT contract_id, purpose FROM contract_purpose_overrides;";
        using var reader = command.ExecuteReader();
        var overrides = new Dictionary<long, ContractPurpose>();

        while (reader.Read())
        {
            if (Enum.TryParse<ContractPurpose>(reader.GetString(1), out var purpose))
            {
                overrides[reader.GetInt64(0)] = purpose;
            }
        }

        return overrides;
    }

    /// <summary>Sets the manual purpose, or removes it when <paramref name="purpose"/> is null.</summary>
    public void Set(long contractId, ContractPurpose? purpose)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = purpose is null
            ? "DELETE FROM contract_purpose_overrides WHERE contract_id = $contract;"
            : """
              INSERT INTO contract_purpose_overrides VALUES ($contract, $purpose, $at)
              ON CONFLICT (contract_id) DO UPDATE SET purpose = excluded.purpose, decided_at = excluded.decided_at;
              """;
        command.Parameters.AddWithValue("$contract", contractId);
        command.Parameters.AddWithValue("$purpose", purpose?.ToString() ?? "");
        command.Parameters.AddWithValue("$at", StoredValues.Format(clock.GetUtcNow()));
        command.ExecuteNonQuery();
    }
}
