using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.App.ViewModels.Review;

/// <summary>
/// One choice in the assignment popup. Income options carry their category.
/// </summary>
public sealed record AssignmentOptionViewModel(string Label, ManualAssignment Assignment)
{
    /// <summary>The non-income decisions first, then one income option per category.</summary>
    public static IReadOnlyList<AssignmentOptionViewModel> All()
    {
        var notIncome = new[]
        {
            AssignmentKind.LoanReceived, AssignmentKind.LoanRepayment, AssignmentKind.InternalTransfer,
            AssignmentKind.ShipReplacement, AssignmentKind.Gift, AssignmentKind.Ignored,
        }.Select(kind => new AssignmentOptionViewModel(UiText.AssignmentName(kind), ManualAssignment.NotIncome(kind)));

        var income = Enum.GetValues<IncomeCategory>()
            .Select(category => new AssignmentOptionViewModel(UiText.CategoryName(category), ManualAssignment.AsIncome(category)));

        return [.. notIncome, .. income];
    }
}
