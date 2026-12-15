using EveIncomeCockpit.App.Income;
using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.App.ViewModels.Review;

/// <summary>
/// One payment in the review sheet: date, character, what the journal says about it, and the user's decision.
/// </summary>
public sealed class ReviewItemViewModel(ClassifiedEntry item)
{
    public ClassifiedEntry Item { get; } = item;

    public string Date { get; } = UiText.DateTime(item.Entry.Date);

    public string Character { get; } = item.CharacterName;

    public string Description { get; } = item.Entry.Description;

    public string Type { get; } = UiText.RefTypeName(item.Entry.RefType, item.Entry.Amount);

    public string Amount { get; } = item.Entry.Amount is { } amount ? UiText.Isk(amount) : UiText.NotFetched;

    public string Decision { get; } = item.Assignment is { } assignment
        ? assignment.Kind == AssignmentKind.Income && assignment.Category is { } category ? UiText.CategoryName(category) : UiText.AssignmentName(assignment.Kind)
        : "";
}
