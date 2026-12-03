using System.Globalization;

using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Trading;

namespace EveIncomeCockpit.App.Contracts;

/// <summary>
/// Turns contract views into list rows with a content summary, the other party and the full detail.
/// Names of outside players are not looked up; they show as "outside".
/// </summary>
public sealed class ContractRows(
    ContractLedger ledger,
    IReadOnlySet<long> ownCharacterIds,
    IReadOnlyDictionary<string, string> characterNames,
    IReadOnlyDictionary<int, ItemType> types,
    PriceBook prices,
    DateTimeOffset now)
{
    private const int SummaryItems = 2;

    private readonly Lazy<ILookup<long, ContractFee>> _feesByContract = new(() => ledger.Fees.ToLookup(fee => fee.ContractId));
    private readonly Lazy<Dictionary<long, CourierEvent>> _courierByContract =
        new(() => CourierCosts.Of(ledger.Views, ownCharacterIds).ToDictionary(courier => courier.ContractId));

    public ContractListRow Row(ContractView view)
    {
        ArgumentNullException.ThrowIfNull(view);

        var contract = view.Contract;
        var income = ledger.IncomeByContract.GetValueOrDefault(contract.ContractId);
        var observers = ledger.Observers.GetValueOrDefault(contract.ContractId) ?? [];
        var items = Items(view);
        var partner = Partner(contract);

        return new ContractListRow(
            contract.ContractId,
            contract.DateIssued,
            view.Purpose,
            contract.Status,
            string.Join(", ", observers.Select(id => characterNames.GetValueOrDefault(id, id))),
            contract.Type == ContractType.Courier ? contract.Reward : contract.Price,
            view.Payment?.Entry?.Amount,
            view.Payment?.IsConflict == true,
            ContractPending.IsPending(view, ownCharacterIds, now),
            income is null ? null : WalletIncome.CategoryOf(income.Shares),
            income?.IsMixed == true,
            view.Items is null && contract.Type is ContractType.ItemExchange or ContractType.Auction,
            Summary(contract, items),
            partner,
            ContractContents.Of(view.Items ?? [], typeId => types.GetValueOrDefault(typeId)),
            contract.Type == ContractType.Courier ? contract.Collateral : null,
            CostsOf(contract.ContractId),
            new ContractDetail(view, partner, items, PaidBy(view), income, ledger.ManualPurposes.Contains(contract.ContractId)));
    }

    private decimal CostsOf(long contractId)
    {
        var fees = _feesByContract.Value[contractId].Sum(fee => fee.Amount);
        var courier = _courierByContract.Value.GetValueOrDefault(contractId);

        return fees - (courier?.RewardPaid ?? 0m);
    }

    private List<ContractDetailItem> Items(ContractView view)
    {
        return (view.Items ?? [])
            .Select(item => new ContractDetailItem(NameOf(item.TypeId), item.Quantity, item.IsIncluded, prices.Find(item.TypeId)?.Price * item.Quantity))
            .OrderByDescending(item => item.Value ?? -1m)
            .ToList();
    }

    private static string Summary(Contract contract, List<ContractDetailItem> items)
    {
        if (items.Count == 0)
        {
            return contract.Title;
        }

        var shown = items.Take(SummaryItems).Select(item => $"{UiText.Quantity(item.Quantity)}× {item.Name}");
        var more = items.Count > SummaryItems ? UiText.MoreItems(items.Count - SummaryItems) : "";

        return string.Join(", ", shown) + more;
    }

    private string Partner(Contract contract)
    {
        var issuerIsOwn = ownCharacterIds.Contains(contract.IssuerId);
        var other = issuerIsOwn ? (contract.AcceptorId != 0 ? contract.AcceptorId : contract.AssigneeId) : contract.IssuerId;

        if (issuerIsOwn && other == contract.IssuerCorporationId)
        {
            return UiText.OwnCorporation;
        }

        return ownCharacterIds.Contains(other)
            ? characterNames.GetValueOrDefault(other.ToString(CultureInfo.InvariantCulture), UiText.OwnCharacter)
            : other == 0 ? UiText.PublicContract : UiText.OutsideParty;
    }

    private string? PaidBy(ContractView view)
    {
        return view.Payment?.Entry is { } entry
            ? characterNames.GetValueOrDefault(entry.OwnerCharacterId.ToString(CultureInfo.InvariantCulture))
            : null;
    }

    private string NameOf(int typeId)
    {
        return types.TryGetValue(typeId, out var type) ? type.Name(UiText.IsGerman) : typeId.ToString(CultureInfo.InvariantCulture);
    }
}
