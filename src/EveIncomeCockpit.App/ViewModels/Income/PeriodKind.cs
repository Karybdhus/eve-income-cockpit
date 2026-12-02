namespace EveIncomeCockpit.App.ViewModels.Income;

/// <summary>
/// How a period is offered: a fixed button, a stored month, or the custom from–to range.
/// </summary>
public enum PeriodKind
{
    Fixed,
    Month,
    Custom,
}
