using System.Globalization;

using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Buyback;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Buyback;

namespace EveIncomeCockpit.App.Buyback;

/// <summary>A corporation's buyback rule as the form holds it: the percents as typed and the chosen groups.</summary>
public sealed record BuybackRuleFields(string Percent, IReadOnlySet<int> Allowed, IReadOnlySet<int> Blocked)
{
    public string Tolerance { get; init; } = "";
}

/// <summary>An item group the user can allow or block, with CCP's English name.</summary>
public sealed record BuybackGroup(int GroupId, string Name);

/// <summary>
/// Turns a buyback rule into form fields and back. Every item group of the game is offered, so a group no member has
/// sent yet can be blocked too; groups the app has only seen in synced items are added, and a saved group whose name is
/// unknown keeps its id.
/// </summary>
public sealed class BuybackRuleText(BuybackRuleStore rules, ItemTypeStore types, ItemGroupLibrary groups)
{
    public BuybackRuleFields Of(long corporationId)
    {
        var rule = rules.For(corporationId);

        return new BuybackRuleFields(UiText.PercentNumber(rule.MaxShare), rule.AllowedGroups, rule.BlockedGroups)
        {
            Tolerance = UiText.PercentNumber(rule.Tolerance),
        };
    }

    /// <summary>Every known group of tradable items plus any saved one, sorted by name; NPC groups are left out.</summary>
    public IReadOnlyList<BuybackGroup> Groups(BuybackRuleFields fields)
    {
        ArgumentNullException.ThrowIfNull(fields);

        var names = GroupNames();
        var game = groups.Current.Where(group => group.CategoryId != EveIds.CategoryEntity).Select(group => group.GroupId);
        var seen = types.GroupNames().Keys.Where(id => types.GroupCategory(id) != EveIds.CategoryEntity);

        return game.Concat(seen).Concat(fields.Allowed).Concat(fields.Blocked).Distinct()
            .Select(id => new BuybackGroup(id, NameOf(id, names)))
            .OrderBy(group => group.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    public string Names(IEnumerable<int> groupIds)
    {
        var names = GroupNames();

        return string.Join(", ", groupIds.Select(id => NameOf(id, names)).Order(StringComparer.CurrentCultureIgnoreCase));
    }

    /// <summary>Saves the rule when both percents are valid; returns the problem otherwise, or an empty text.</summary>
    public string Save(long corporationId, BuybackRuleFields fields)
    {
        ArgumentNullException.ThrowIfNull(fields);

        if (Share(fields.Percent) is not { } share || !BuybackRules.IsValidShare(share))
        {
            return UiText.BuybackPercentInvalid;
        }

        if (Share(fields.Tolerance) is not { } tolerance || !BuybackRules.IsValidTolerance(tolerance))
        {
            return UiText.BuybackToleranceInvalid;
        }

        rules.Save(corporationId, new BuybackRules(share, fields.Allowed, fields.Blocked) { Tolerance = tolerance });

        return "";
    }

    private static decimal? Share(string percentText)
    {
        var text = percentText.Trim().TrimEnd('%').Trim().Replace(',', '.');

        return decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var percent) ? percent / 100m : null;
    }

    // Names from the game's group list in the UI language win; synced names only fill in groups newer than the list.
    private Dictionary<int, string> GroupNames()
    {
        var names = types.GroupNames().ToDictionary(pair => pair.Key, pair => pair.Value);

        foreach (var group in groups.Current)
        {
            names[group.GroupId] = group.Name(UiText.IsGerman);
        }

        return names;
    }

    private static string NameOf(int groupId, IReadOnlyDictionary<int, string> names)
    {
        return names.GetValueOrDefault(groupId, groupId.ToString(CultureInfo.InvariantCulture));
    }
}
