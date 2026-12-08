using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.App.ViewModels.Review;

/// <summary>
/// The "to review" footer, shown on every page while payments without evidence are open; a click slides up a sheet
/// with those payments, and each one opens a popup where the user decides what it is. Decisions can be undone; with
/// nothing open the settings page opens the sheet for them.
/// </summary>
public sealed partial class ReviewViewModel : ViewModelBase
{
    private readonly AppServices _services;
    private readonly Action _dataChanged;

    [ObservableProperty]
    private string _summary = "";

    [ObservableProperty]
    private bool _isSheetOpen;

    [ObservableProperty]
    private IReadOnlyList<ReviewItemViewModel> _open = [];

    [ObservableProperty]
    private IReadOnlyList<ReviewItemViewModel> _decided = [];

    [ObservableProperty]
    private ReviewItemViewModel? _selected;

    public ReviewViewModel(AppServices services, Action dataChanged)
    {
        _services = services;
        _dataChanged = dataChanged;
        Reload();
    }

    public IReadOnlyList<AssignmentOptionViewModel> NotIncomeOptions { get; } =
        AssignmentOptionViewModel.All().Where(option => !option.Assignment.CountsAsIncome).ToList();

    public IReadOnlyList<AssignmentOptionViewModel> IncomeOptions { get; } =
        AssignmentOptionViewModel.All().Where(option => option.Assignment.CountsAsIncome).ToList();

    public bool IsDialogOpen => Selected is not null;

    public bool HasOpen => Open.Count > 0;

    public bool HasDecided => Decided.Count > 0;

    public string Chevron => IsSheetOpen ? "▾" : "▴";

    public bool ShowsFooter => HasOpen || IsSheetOpen;

    /// <summary>Reads all stored payments again, e.g. after a sync.</summary>
    public void Reload()
    {
        var all = _services.IncomeReport.Load(ReportingPeriod.AllTime(_services.Clock.GetUtcNow(), _services.Clock.LocalTimeZone)).Entries;

        Open = all.Where(item => item.IsOpen).OrderByDescending(item => item.Entry.Amount).Select(item => new ReviewItemViewModel(item)).ToList();
        Decided = all.Where(item => item.Assignment is not null).Select(item => new ReviewItemViewModel(item)).ToList();
        Summary = UiText.ReviewSummary(Open.Count, Open.Sum(item => item.Item.Entry.Amount ?? 0m));
    }

    [RelayCommand]
    private void OpenSheet()
    {
        IsSheetOpen = true;
    }

    [RelayCommand]
    private void ToggleSheet()
    {
        IsSheetOpen = !IsSheetOpen;
    }

    [RelayCommand]
    private void Choose(ReviewItemViewModel item)
    {
        Selected = item;
    }

    [RelayCommand]
    private void CloseDialog()
    {
        Selected = null;
    }

    [RelayCommand]
    private void Assign(AssignmentOptionViewModel option)
    {
        if (Selected is { } item)
        {
            _services.Assignments.Assign(item.Item.Entry.OwnerCharacterId, item.Item.Entry.Id, option.Assignment);
            Selected = null;
            Apply();
        }
    }

    [RelayCommand]
    private void Undo(ReviewItemViewModel item)
    {
        _services.Assignments.Remove(item.Item.Entry.OwnerCharacterId, item.Item.Entry.Id);
        Apply();
    }

    partial void OnOpenChanged(IReadOnlyList<ReviewItemViewModel> value)
    {
        OnPropertyChanged(nameof(HasOpen));
        OnPropertyChanged(nameof(ShowsFooter));
    }

    partial void OnDecidedChanged(IReadOnlyList<ReviewItemViewModel> value)
    {
        OnPropertyChanged(nameof(HasDecided));
    }

    partial void OnIsSheetOpenChanged(bool value)
    {
        OnPropertyChanged(nameof(Chevron));
        OnPropertyChanged(nameof(ShowsFooter));
    }

    partial void OnSelectedChanged(ReviewItemViewModel? value)
    {
        OnPropertyChanged(nameof(IsDialogOpen));
    }

    private void Apply()
    {
        Reload();
        _dataChanged();
    }
}
