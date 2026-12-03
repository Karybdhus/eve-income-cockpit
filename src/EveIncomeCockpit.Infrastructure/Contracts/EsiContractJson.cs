using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.Infrastructure.Contracts;

/// <summary>
/// Validates the personal contract and contract item responses. Anything malformed rejects the whole
/// response; nothing half-parsed is stored.
/// </summary>
public static class EsiContractJson
{
    public static IReadOnlyList<Contract> ParseContracts(string body)
    {
        return EsiAssetJson.ParseList<ContractDto>(body, "contracts").Select(dto => dto.ToContract()).ToList();
    }

    public static IReadOnlyList<ContractItem> ParseItems(string body)
    {
        return EsiAssetJson.ParseList<ItemDto>(body, "contract items").Select(dto => dto.ToItem()).ToList();
    }

    private sealed record ContractDto(
        long ContractId,
        string Type,
        string Status,
        long IssuerId,
        long IssuerCorporationId,
        long AssigneeId,
        long AcceptorId,
        bool ForCorporation,
        decimal? Price,
        decimal? Reward,
        decimal? Collateral,
        DateTimeOffset DateIssued,
        DateTimeOffset DateExpired,
        DateTimeOffset? DateCompleted,
        long? StartLocationId,
        string? Title)
    {
        public Contract ToContract()
        {
            if (ContractId <= 0 || IssuerId <= 0)
            {
                throw new SyncImportException("ESI contract without id or issuer.");
            }

            return new Contract(ContractId, ContractCodes.ParseType(Type), ContractCodes.ParseStatus(Status), IssuerId,
                IssuerCorporationId, AssigneeId, AcceptorId, ForCorporation, Price, Reward, Collateral, DateIssued, DateExpired,
                DateCompleted, StartLocationId, Title ?? string.Empty);
        }
    }

    private sealed record ItemDto(long RecordId, int TypeId, long Quantity, bool IsIncluded)
    {
        public ContractItem ToItem()
        {
            if (Quantity <= 0 || TypeId <= 0)
            {
                throw new SyncImportException("ESI contract item without type or quantity.");
            }

            return new ContractItem(RecordId, TypeId, Quantity, IsIncluded);
        }
    }
}
