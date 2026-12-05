using Avalonia.Media;

using EveIncomeCockpit.App.Charts;
using EveIncomeCockpit.App.Income;
using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.App.ViewModels.Income;

/// <summary>
/// One payment in the income table: when, who, which income type (as a coloured badge), the journal
/// type as evidence and the amount.
/// </summary>
public sealed class PaymentRowViewModel(ClassifiedEntry item)
{
    private static readonly IBrush Neutral = new SolidColorBrush(Color.Parse("#8a96a6"));

    public IncomeCategory? Category { get; } = item.Category;

    public string Date { get; } = UiText.DateTime(item.Entry.Date);

    public DateTimeOffset DateValue { get; } = item.Entry.Date;

    public string Character { get; } = item.CharacterName;

    public string Kind => item.Assignment is { CountsAsIncome: false } decision
        ? UiText.AssignmentName(decision.Kind)
        : Category is { } category ? UiText.CategoryName(category) + (item.IsContractAssumption ? UiText.AssumedMark : "")
        : UiText.JournalCategoryName(item.Classification.Category);

    public IBrush BadgeBrush => Category is { } category ? CategoryColors.For(category) : Neutral;

    public string Source { get; } = item.TradedItem is { } traded
        ? UiText.RefTypeName(item.Entry.RefType, item.Entry.Amount) + " · " + traded
        : UiText.RefTypeName(item.Entry.RefType, item.Entry.Amount);

    public string Amount { get; } = item.Entry.Amount is { } amount ? UiText.Isk(amount) : UiText.Unknown;

    public decimal AmountValue { get; } = item.Entry.Amount ?? 0m;

    public bool IsIncoming { get; } = item.Entry.Amount > 0m;

    public bool IsOutgoing { get; } = item.Entry.Amount < 0m;
}
