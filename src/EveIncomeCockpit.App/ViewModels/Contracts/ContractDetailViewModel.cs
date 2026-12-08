using CommunityToolkit.Mvvm.ComponentModel;

using EveIncomeCockpit.App.Contracts;
using EveIncomeCockpit.Core.Contracts;

namespace EveIncomeCockpit.App.ViewModels.Contracts;

/// <summary>
/// The detail of one contract: facts, items, the proven payment, how the receipt counts as income, and the
/// purpose, which the user can set by hand or leave automatic.
/// </summary>
public sealed partial class ContractDetailViewModel : ObservableObject
{
    private readonly long _contractId;
    private readonly Action<long, ContractPurpose?> _setPurpose;

    [ObservableProperty]
    private PurposeOption _selectedPurpose;

    public ContractDetailViewModel(ContractDetail detail, Action<long, ContractPurpose?> setPurpose)
    {
        ArgumentNullException.ThrowIfNull(detail);

        var view = detail.View;
        var contract = view.Contract;
        _contractId = contract.ContractId;
        _setPurpose = setPurpose;

        var heading = $"{UiText.PurposeName(view.Purpose)}{(detail.IsManualPurpose ? UiText.ManualPurposeMark : "")} · {UiText.StatusName(contract.Status)} · {detail.Partner}";
        Summary = new ContractSummaryViewModel(heading, contract, detail.Items, detail.AppraisalShare);
        Payment = view.Payment?.Entry is { } entry ? $"{UiText.Isk(entry.Amount ?? 0m)} · {UiText.PaidOn(entry.Date, detail.PaidBy)}" : UiText.DetailNoPayment;
        Income = detail.Income?.Shares.Select(share => $"{(share.Category is { } category ? UiText.CategoryName(category) : UiText.Unassigned)}: {UiText.Isk(share.Amount)}").ToList() ?? [];
        IncomeNote = detail.Income is { ByQuantity: true } ? UiText.DetailByQuantity : UiText.DetailIncomeAssumed;
        PurposeOptions = PurposeOption.All;
        _selectedPurpose = detail.IsManualPurpose ? PurposeOptions.First(option => option.Purpose == view.Purpose) : PurposeOptions[0];
    }

    public ContractSummaryViewModel Summary { get; }

    public string Payment { get; }

    public IReadOnlyList<string> Income { get; }

    public bool HasIncome => Income.Count > 0;

    public string IncomeNote { get; }

    public IReadOnlyList<PurposeOption> PurposeOptions { get; }

    partial void OnSelectedPurposeChanged(PurposeOption value)
    {
        _setPurpose(_contractId, value.Purpose);
    }
}
