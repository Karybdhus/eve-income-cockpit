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

        Heading = $"{UiText.PurposeName(view.Purpose)}{(detail.IsManualPurpose ? UiText.ManualPurposeMark : "")} · {UiText.StatusName(contract.Status)} · {detail.Partner}";
        Title = contract.Title;
        JaniceUrl = JaniceLink.Find(contract.Title);
        Facts = Fact.Of(contract);
        Items = detail.Items.Select(item => new ItemLine(item)).ToList();
        Payment = view.Payment?.Entry is { } entry ? $"{UiText.Isk(entry.Amount ?? 0m)} · {UiText.PaidOn(entry.Date, detail.PaidBy)}" : UiText.DetailNoPayment;
        Income = detail.Income?.Shares.Select(share => $"{(share.Category is { } category ? UiText.CategoryName(category) : UiText.Unassigned)}: {UiText.Isk(share.Amount)}").ToList() ?? [];
        IncomeNote = detail.Income is { ByQuantity: true } ? UiText.DetailByQuantity : UiText.DetailIncomeAssumed;
        PurposeOptions = PurposeOption.All;
        _selectedPurpose = detail.IsManualPurpose ? PurposeOptions.First(option => option.Purpose == view.Purpose) : PurposeOptions[0];
    }

    public string Heading { get; }

    public string Title { get; }

    public bool HasTitle => Title.Length > 0;

    /// <summary>The Janice appraisal named in the title, to check the price with one click.</summary>
    public Uri? JaniceUrl { get; }

    public bool HasJanice => JaniceUrl is not null;

    public IReadOnlyList<Fact> Facts { get; }

    public IReadOnlyList<ItemLine> Items { get; }

    public bool HasItems => Items.Count > 0;

    public string Payment { get; }

    public IReadOnlyList<string> Income { get; }

    public bool HasIncome => Income.Count > 0;

    public string IncomeNote { get; }

    public IReadOnlyList<PurposeOption> PurposeOptions { get; }

    partial void OnSelectedPurposeChanged(PurposeOption value)
    {
        _setPurpose(_contractId, value.Purpose);
    }

    /// <summary>A labelled fact such as a date or an amount.</summary>
    public sealed record Fact(string Label, string Value)
    {
        public static IReadOnlyList<Fact> Of(Contract contract)
        {
            ArgumentNullException.ThrowIfNull(contract);

            var facts = new List<Fact> { new(UiText.DetailIssued, UiText.DateTime(contract.DateIssued)) };

            facts.Add(contract.DateCompleted is { } completed ? new(UiText.DetailCompleted, UiText.DateTime(completed)) : new(UiText.DetailExpires, UiText.DateTime(contract.DateExpired)));
            AddAmount(facts, UiText.DetailPrice, contract.Price);
            AddAmount(facts, UiText.DetailReward, contract.Reward);
            AddAmount(facts, UiText.DetailCollateral, contract.Collateral);

            return facts;
        }

        private static void AddAmount(List<Fact> facts, string label, decimal? amount)
        {
            if (amount is > 0m)
            {
                facts.Add(new(label, UiText.Isk(amount.Value)));
            }
        }
    }

    /// <summary>One item line: quantity and name, marked when it is asked for rather than offered.</summary>
    public sealed class ItemLine(ContractDetailItem item)
    {
        public string Name { get; } = $"{UiText.Quantity(item.Quantity)}× {item.Name}{(item.IsIncluded ? "" : $" ({UiText.DetailRequested})")}";

        public string Value { get; } = item.Value is { } value ? UiText.ShortIsk(value) : UiText.NoPrice;
    }
}
