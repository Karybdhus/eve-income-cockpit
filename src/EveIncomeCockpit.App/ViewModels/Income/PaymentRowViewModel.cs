using Avalonia.Media;

using EveIncomeCockpit.App.Charts;
using EveIncomeCockpit.App.Income;
using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.App.ViewModels.Income;

/// <summary>
/// One payment in the income table: when, who, which income type (as a coloured badge), the journal
/// type as evidence and the amount. The income and expense views name the cash flow group instead of the income type.
/// </summary>
public sealed class PaymentRowViewModel(ClassifiedEntry item, bool showFlow = false)
{
    private static readonly IBrush Neutral = SeriesPalette.Grey;

    public IncomeCategory? Category { get; } = item.Category;

    public string Date { get; } = UiText.DateTime(item.Entry.Date);

    public DateTimeOffset DateValue { get; } = item.Entry.Date;

    public string Character { get; } = item.CharacterName;

    public string Kind => showFlow ? UiText.CashFlowGroupName(item.FlowGroup)
        : item.Assignment is { Kind: not AssignmentKind.Income } decision
        ? UiText.AssignmentName(decision.Kind)
        : Category is { } category ? UiText.CategoryName(category) + (item.IsContractAssumption ? UiText.AssumedMark : "")
        : UiText.JournalCategoryName(item.Classification.Category);

    public IBrush BadgeBrush => showFlow ? CashFlowColors.For(item.FlowGroup)
        : Category is { } category ? CategoryColors.For(category) : Neutral;

    public string Source { get; } = item.Detail is { } detail
        ? UiText.RefTypeName(item.Entry.RefType, item.Entry.Amount) + " · " + detail
        : UiText.RefTypeName(item.Entry.RefType, item.Entry.Amount);

    public string Amount { get; } = UiText.TableIskOrNotFetched(item.Entry.Amount);

    public decimal AmountValue { get; } = item.Entry.Amount ?? 0m;
}
