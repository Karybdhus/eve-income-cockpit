using CommunityToolkit.Mvvm.ComponentModel;

using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.App.ViewModels.Income;

/// <summary>
/// One selectable reporting period. Fixed ranges are shown as buttons, stored months in a list, and the
/// custom entry has no window of its own: its dates come from the date pickers.
/// </summary>
public sealed partial class PeriodOptionViewModel(string label, PeriodKind kind, Func<DateTimeOffset, ReportingPeriod>? resolve)
    : ObservableObject
{
    [ObservableProperty]
    private bool _isSelected;

    public string Label { get; } = label;

    public PeriodKind Kind { get; } = kind;

    public Func<DateTimeOffset, ReportingPeriod>? Resolve { get; } = resolve;

    /// <summary>Today since midnight, the last 7/30/90 days and everything stored.</summary>
    public static List<PeriodOptionViewModel> Fixed()
    {
        return
        [
            new(UiText.Today, PeriodKind.Fixed, now => ReportingPeriod.LastDays(1, now)),
            new(UiText.LastDays(7), PeriodKind.Fixed, now => ReportingPeriod.LastDays(7, now)),
            new(UiText.LastDays(30), PeriodKind.Fixed, now => ReportingPeriod.LastDays(30, now)),
            new(UiText.LastDays(90), PeriodKind.Fixed, now => ReportingPeriod.LastDays(90, now)),
            new(UiText.AllTime, PeriodKind.Fixed, ReportingPeriod.AllTime),
        ];
    }

    public static PeriodOptionViewModel Custom()
    {
        return new PeriodOptionViewModel(UiText.CustomPeriod, PeriodKind.Custom, null);
    }

    /// <summary>Every calendar month that has stored data, newest first.</summary>
    public static List<PeriodOptionViewModel> StoredMonths((DateTimeOffset Oldest, DateTimeOffset Newest)? stored)
    {
        var months = new List<PeriodOptionViewModel>();

        if (stored is not { } range)
        {
            return months;
        }

        var (oldestYear, oldestMonth) = ReportingPeriod.MonthOf(range.Oldest);
        var (year, month) = ReportingPeriod.MonthOf(range.Newest);

        while (year > oldestYear || (year == oldestYear && month >= oldestMonth))
        {
            var (y, m) = (year, month);
            months.Add(new PeriodOptionViewModel(UiText.MonthName(y, m), PeriodKind.Month, _ => ReportingPeriod.Month(y, m)));
            (year, month) = month == 1 ? (year - 1, 12) : (year, month - 1);
        }

        return months;
    }
}
