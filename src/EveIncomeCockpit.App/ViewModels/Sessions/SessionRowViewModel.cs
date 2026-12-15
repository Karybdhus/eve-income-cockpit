using CommunityToolkit.Mvvm.Input;

using EveIncomeCockpit.Core.Sessions;

namespace EveIncomeCockpit.App.ViewModels.Sessions;

/// <summary>One session: name and start, its members, duration and result, with end and delete actions.</summary>
public sealed partial class SessionRowViewModel(SessionResult result, IReadOnlyDictionary<long, string> names, Action<long> end, Action<long> delete)
{
    public string Name { get; } = result.Session.Name;

    public string Started { get; } = UiText.DateTime(result.Session.Start);

    public string Members { get; } = string.Join(", ", result.Session.Members.Select(member => names.GetValueOrDefault(member, member.ToString(System.Globalization.CultureInfo.InvariantCulture))));

    public string Summary { get; } = UiText.SessionSummary(result.Duration, result.Session.Members.Count, result.BountyPayments);

    public string Earned { get; } = result.NetBounties is { } net ? UiText.Isk(net) : UiText.NotFetched;

    public string PerHour { get; } = UiText.SessionPerHour(result.PerHour, result.PerCharacterHour);

    public string Ess { get; } = UiText.EssInWindow(result.EssInWindow);

    public bool HasEss => Ess.Length > 0;

    public bool IsRunning { get; } = result.Session.IsRunning;

    [RelayCommand]
    private void End()
    {
        end(result.Session.Id);
    }

    [RelayCommand]
    private void Delete()
    {
        delete(result.Session.Id);
    }
}
