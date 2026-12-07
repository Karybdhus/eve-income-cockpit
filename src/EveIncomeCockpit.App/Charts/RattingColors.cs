using Avalonia.Media;

using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.App.Charts;

/// <summary>
/// Series colours of the ratting page, taken from the checked category palette: bounties keep the ratting blue,
/// loot keeps the loot colour, ESS borrows the amber and escalation sales the violet that no other ratting series uses.
/// </summary>
public static class RattingColors
{
    public static IBrush Bounties { get; } = CategoryColors.For(IncomeCategory.Ratting);

    public static IBrush Ess { get; } = CategoryColors.For(IncomeCategory.Mining);

    public static IBrush Loot { get; } = CategoryColors.For(IncomeCategory.Loot);

    public static IBrush Escalations { get; } = CategoryColors.For(IncomeCategory.Industry);
}
