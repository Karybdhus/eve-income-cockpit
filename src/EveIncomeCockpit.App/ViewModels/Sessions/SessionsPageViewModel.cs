using System.Globalization;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EveIncomeCockpit.App.Sessions;
using EveIncomeCockpit.App.ViewModels.Assets;

namespace EveIncomeCockpit.App.ViewModels.Sessions;

/// <summary>
/// The sessions page: choose characters and a name, start a session now or enter one afterwards; running sessions with
/// their figures so far and an end button; finished sessions with their result.
/// </summary>
public sealed partial class SessionsPageViewModel : ViewModelBase, IRefreshOnShow
{
    private readonly SessionReport _report;

    [ObservableProperty]
    private IReadOnlyList<CharacterToggleViewModel> _characters = [];

    [ObservableProperty]
    private IReadOnlyList<SessionRowViewModel> _running = [];

    [ObservableProperty]
    private IReadOnlyList<SessionRowViewModel> _finished = [];

    [ObservableProperty]
    private string _name = "";

    [ObservableProperty]
    private DateTime? _day;

    [ObservableProperty]
    private string _fromTime = "";

    [ObservableProperty]
    private string _toTime = "";

    [ObservableProperty]
    private string _problem = "";

    public SessionsPageViewModel(SessionReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        _report = report;
        Characters = report.CharacterNames()
            .OrderBy(pair => pair.Value, StringComparer.CurrentCulture)
            .Select(pair => new CharacterToggleViewModel(pair.Key.ToString(CultureInfo.InvariantCulture), pair.Value, () => { }) { IsSelected = false })
            .ToList();
        Day = TimeZoneInfo.ConvertTime(report.Clock.GetUtcNow(), report.Clock.LocalTimeZone).Date;
        Load();
    }

    public bool HasRunning => Running.Count > 0;

    public bool HasNoFinished => Finished.Count == 0;

    public bool HasProblem => Problem.Length > 0;

    public void Refresh()
    {
        Load();
    }

    [RelayCommand]
    private void Start()
    {
        Show(_report.Start(SessionTitle(), Chosen()) is { } problem ? UiText.SessionProblemText(problem) : "");
    }

    [RelayCommand]
    private void Enter()
    {
        if (Day is not { } day || !TryTime(FromTime, out var from) || !TryTime(ToTime, out var to))
        {
            Show(UiText.InvalidSessionTime);
            return;
        }

        var start = Local(day + from);
        var end = Local(day + to + (to <= from ? TimeSpan.FromDays(1) : TimeSpan.Zero));

        Show(_report.Enter(SessionTitle(), start, end, Chosen()) is { } problem ? UiText.SessionProblemText(problem) : "");
    }

    private void Show(string problem)
    {
        Problem = problem;
        OnPropertyChanged(nameof(HasProblem));
        Load();
    }

    private void Load()
    {
        var names = _report.CharacterNames();
        var rows = _report.Load().Select(result => new SessionRowViewModel(result, names, EndSession, DeleteSession)).ToList();

        Running = rows.Where(row => row.IsRunning).ToList();
        Finished = rows.Where(row => !row.IsRunning).ToList();
        OnPropertyChanged(nameof(HasRunning));
        OnPropertyChanged(nameof(HasNoFinished));
    }

    private void EndSession(long sessionId)
    {
        _report.End(sessionId);
        Load();
    }

    private void DeleteSession(long sessionId)
    {
        _report.Delete(sessionId);
        Load();
    }

    private List<long> Chosen()
    {
        return Characters.Where(toggle => toggle.IsSelected).Select(toggle => long.Parse(toggle.CharacterId, CultureInfo.InvariantCulture)).ToList();
    }

    private string SessionTitle()
    {
        return string.IsNullOrWhiteSpace(Name) ? UiText.SessionsPage : Name.Trim();
    }

    private DateTimeOffset Local(DateTime local)
    {
        var zone = _report.Clock.LocalTimeZone;

        return new DateTimeOffset(local, zone.GetUtcOffset(local));
    }

    private static bool TryTime(string text, out TimeSpan time)
    {
        return TimeSpan.TryParseExact(text.Trim(), [@"h\:mm", @"hh\:mm"], CultureInfo.InvariantCulture, out time) && time < TimeSpan.FromDays(1);
    }
}
