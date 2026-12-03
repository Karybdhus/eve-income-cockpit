using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.App.ViewModels.Income;

/// <summary>
/// The period choice shared by the income pages: fixed ranges as buttons, stored months in a list and
/// two date fields that are always visible. The fields show the dates of whatever is selected; changing
/// one of them switches to that custom range. Raises <see cref="Changed"/> whenever the window changes.
/// </summary>
public sealed partial class PeriodSelectorViewModel : ObservableObject
{
    private const int DefaultFixed = 2;

    private readonly TimeProvider _clock;
    private (DateTimeOffset Oldest, DateTimeOffset Newest)? _stored;
    private bool _showingSelection;

    [ObservableProperty]
    private IReadOnlyList<PeriodOptionViewModel> _months;

    [ObservableProperty]
    private PeriodOptionViewModel? _selectedMonth;

    [ObservableProperty]
    private PeriodOptionViewModel _selected;

    [ObservableProperty]
    private DateTime? _customFrom;

    [ObservableProperty]
    private DateTime? _customTo;

    public PeriodSelectorViewModel(TimeProvider clock, (DateTimeOffset Oldest, DateTimeOffset Newest)? stored)
    {
        _clock = clock;
        _stored = stored;
        _months = PeriodOptionViewModel.StoredMonths(stored, _clock.LocalTimeZone);
        _selected = Fixed[DefaultFixed];
        _selected.IsSelected = true;
        ShowSelectionInDateFields();
    }

    public event EventHandler? Changed;

    public IReadOnlyList<PeriodOptionViewModel> Fixed { get; } = PeriodOptionViewModel.Fixed();

    public PeriodOptionViewModel Custom { get; } = PeriodOptionViewModel.Custom();

    public ReportingPeriod Current()
    {
        if (Selected.Resolve is { } resolve)
        {
            return resolve(_clock.GetUtcNow(), _clock.LocalTimeZone);
        }

        var to = DateOnly.FromDateTime(CustomTo ?? _clock.GetLocalNow().Date);
        var from = DateOnly.FromDateTime(CustomFrom ?? to.ToDateTime(TimeOnly.MinValue));

        return ReportingPeriod.Days(from, to, _clock.LocalTimeZone);
    }

    /// <summary>Adds months that appeared through a sync, keeping the current choice where possible.</summary>
    public void UpdateStoredRange((DateTimeOffset Oldest, DateTimeOffset Newest)? stored)
    {
        if (stored == _stored)
        {
            return;
        }

        _stored = stored;
        var selectedMonth = SelectedMonth?.Label;
        Months = PeriodOptionViewModel.StoredMonths(stored, _clock.LocalTimeZone);
        SelectedMonth = Months.FirstOrDefault(month => month.Label == selectedMonth);
    }

    /// <summary>Marks the month list as the active choice, like a selected button.</summary>
    public bool IsMonthSelected => Selected.Kind == PeriodKind.Month;

    [RelayCommand]
    private void Select(PeriodOptionViewModel option)
    {
        Selected.IsSelected = false;
        Selected = option;
        Selected.IsSelected = true;

        if (option.Kind != PeriodKind.Month)
        {
            SelectedMonth = null;
        }
    }

    partial void OnSelectedMonthChanged(PeriodOptionViewModel? value)
    {
        if (value is not null && value != Selected)
        {
            Select(value);
        }
    }

    partial void OnSelectedChanged(PeriodOptionViewModel value)
    {
        OnPropertyChanged(nameof(IsMonthSelected));

        if (value.Kind != PeriodKind.Custom)
        {
            ShowSelectionInDateFields();
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    partial void OnCustomFromChanged(DateTime? value)
    {
        UseDateFields();
    }

    partial void OnCustomToChanged(DateTime? value)
    {
        UseDateFields();
    }

    // A date typed or picked by the user means: this exact range. Updates made by the selector itself are ignored.
    private void UseDateFields()
    {
        if (_showingSelection)
        {
            return;
        }

        if (Selected.Kind == PeriodKind.Custom)
        {
            Changed?.Invoke(this, EventArgs.Empty);
            return;
        }

        Select(Custom);
    }

    // Nothing is known before the first sync, so a period reaching further back shows the oldest stored day.
    private void ShowSelectionInDateFields()
    {
        var period = Current();
        var oldest = _stored?.Oldest ?? _clock.GetLocalNow();
        var from = period.From < oldest && (_stored is not null || period.From == DateTimeOffset.MinValue) ? oldest : period.From;

        _showingSelection = true;
        CustomFrom = TimeZoneInfo.ConvertTime(from, _clock.LocalTimeZone).Date;
        CustomTo = TimeZoneInfo.ConvertTime(period.To.AddTicks(-1), _clock.LocalTimeZone).Date;
        _showingSelection = false;
    }
}
