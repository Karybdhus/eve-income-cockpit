using CommunityToolkit.Mvvm.ComponentModel;

using EveIncomeCockpit.App.Colonies;
using EveIncomeCockpit.Core.Colonies;

namespace EveIncomeCockpit.App.ViewModels.Colonies;

/// <summary>
/// The colonies of one character as a section that opens on demand. The heading sums up what needs the player:
/// expired extractors and the next end of a running one.
/// </summary>
public sealed partial class ColonyCharacterViewModel(string name, string summary, bool needsAttention, IReadOnlyList<ColonyRowViewModel> colonies)
    : ObservableObject
{
    [ObservableProperty]
    private bool _isExpanded;

    public string Name { get; } = name;

    public string Summary { get; } = summary;

    public bool NeedsAttention { get; } = needsAttention;

    public IReadOnlyList<ColonyRowViewModel> Colonies { get; } = colonies;

    /// <summary>One section per character, by name; inside, colonies by system and orbit.</summary>
    public static IReadOnlyList<ColonyCharacterViewModel> Of(IReadOnlyList<ColonyRow> rows, DateTimeOffset now, IReadOnlySet<string> expanded)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(expanded);

        return rows.GroupBy(row => row.Character)
            .OrderBy(group => group.Key, StringComparer.CurrentCultureIgnoreCase)
            .Select(group => SectionOf(group.Key, group.ToList(), now, expanded.Contains(group.Key)))
            .ToList();
    }

    private static ColonyCharacterViewModel SectionOf(string character, List<ColonyRow> rows, DateTimeOffset now, bool isExpanded)
    {
        var statuses = rows.Select(row => row.Status).ToList();
        var next = statuses.Select(status => status.NextExpiry).Where(expiry => expiry is not null).Min();
        var colonies = rows.OrderBy(row => SystemOf(row.Planet), StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(row => row.Status.Colony.PlanetId)
            .Select(row => ColonyRowViewModel.Of(row, now))
            .ToList();
        var summary = UiText.ColonySectionSummary(rows.Count, statuses.Sum(status => status.Running), statuses.Sum(status => status.Expired),
            next is { } end ? end - now : null);

        return new ColonyCharacterViewModel(character, summary, statuses.Exists(status => status.State == ColonyState.Expired), colonies)
        {
            IsExpanded = isExpanded,
        };
    }

    // A planet is named after its system plus the orbit numeral; the numeral sorts by planet id instead.
    private static string SystemOf(string planet)
    {
        var space = planet.LastIndexOf(' ');

        return space > 0 ? planet[..space] : planet;
    }
}
