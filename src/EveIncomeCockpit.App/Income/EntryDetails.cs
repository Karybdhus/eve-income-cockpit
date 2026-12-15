using EveIncomeCockpit.App.Contracts;
using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.App.Income;

/// <summary>
/// What stands behind a journal entry, for the evidence column of the income page: the item a market sale or a filled
/// buy order moved, the skill a skill purchase bought, or the items of the contract a contract payment or fee belongs
/// to. Each comes from the entry's context id; an entry without one, or whose target is not stored, names nothing.
/// </summary>
public sealed class EntryDetails(
    IReadOnlyDictionary<int, ItemType> types,
    IReadOnlyDictionary<(long OwnerCharacterId, long TransactionId), (int TypeId, long Quantity)> traded,
    ContractLedger contracts)
{
    public string? Of(JournalEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        if (entry.ContextId is not { } contextId)
        {
            return null;
        }

        return entry.ContextIdType switch
        {
            "market_transaction_id" => TradedItem(entry.OwnerCharacterId, contextId),
            "contract_id" => ContractItems(contextId),
            "type_id" when entry.RefType == "skill_purchase" => SkillName(contextId, entry.Description),
            _ => null,
        };
    }

    private string? TradedItem(long ownerCharacterId, long transactionId)
    {
        return traded.TryGetValue((ownerCharacterId, transactionId), out var item) && NameOf(item.TypeId) is { } name
            ? UiText.TradedItem(name, item.Quantity)
            : null;
    }

    // The offered items say what the contract was about; with several lines the first one stands for them.
    private string? ContractItems(long contractId)
    {
        var offered = contracts.ViewOf(contractId)?.Items?.Where(item => item.IsIncluded).OrderBy(item => item.RecordId).ToList();

        if (offered is not { Count: > 0 } || NameOf(offered[0].TypeId) is not { } name)
        {
            return null;
        }

        return UiText.FirstOfSeveral(UiText.TradedItem(name, offered[0].Quantity), offered.Count - 1);
    }

    // Until the skill's type is looked up, CCP's own description names it in English: "X purchased a skill (Name)".
    private string? SkillName(long typeId, string description)
    {
        if (typeId <= int.MaxValue && NameOf((int)typeId) is { } name)
        {
            return name;
        }

        var open = description.LastIndexOf('(');
        var close = description.LastIndexOf(')');

        return open >= 0 && close > open + 1 ? description[(open + 1)..close] : null;
    }

    // A type not looked up yet names nothing rather than showing its id; the next sync fetches the name.
    private string? NameOf(int typeId)
    {
        return types.TryGetValue(typeId, out var type) ? type.Name(UiText.IsGerman) : null;
    }
}
