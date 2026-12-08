using System.Globalization;

using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Buyback;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Buyback;

namespace EveIncomeCockpit.App.Buyback;

/// <summary>A corporation's buyback rule as the form holds it: the percent as typed and the chosen groups.</summary>
public sealed record BuybackRuleFields(string Percent, IReadOnlySet<int> Allowed, IReadOnlySet<int> Blocked);

/// <summary>An item group the user can allow or block, with CCP's English name.</summary>
public sealed record BuybackGroup(int GroupId, string Name);

/// <summary>
/// Turns a buyback rule into form fields and back. Only groups of item types the app has seen have a name, so those are
/// the ones offered; a saved group whose name is unknown keeps its id.
/// </summary>
public sealed class BuybackRuleText(BuybackRuleStore rules, ItemTypeStore types)
{
    public BuybackRuleFields Of(long corporationId)
    {
        var rule = rules.For(corporationId);

        return new BuybackRuleFields(UiText.PercentNumber(rule.MaxShare), rule.AllowedGroups, rule.BlockedGroups);
    }

    /// <summary>Every known group of tradable items plus any saved one, sorted by name; NPC groups are left out.</summary>
    public IReadOnlyList<BuybackGroup> Groups(BuybackRuleFields fields)
    {
        ArgumentNullException.ThrowIfNull(fields);

        var names = types.GroupNames();

        return names.Keys.Where(id => types.GroupCategory(id) != EveIds.CategoryEntity).Concat(fields.Allowed).Concat(fields.Blocked).Distinct()
            .Select(id => new BuybackGroup(id, NameOf(id, names)))
            .OrderBy(group => group.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    public string Names(IEnumerable<int> groups)
    {
        var names = types.GroupNames();

        return string.Join(", ", groups.Select(id => NameOf(id, names)).Order(StringComparer.CurrentCultureIgnoreCase));
    }

    /// <summary>Saves the rule when the percent is valid; returns the problem otherwise, or an empty text.</summary>
    public string Save(long corporationId, BuybackRuleFields fields)
    {
        ArgumentNullException.ThrowIfNull(fields);

        var parsed = decimal.TryParse(fields.Percent.Trim().TrimEnd('%').Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var percent);
        var share = percent / 100m;

        if (!parsed || !BuybackRules.IsValidShare(share))
        {
            return UiText.BuybackPercentInvalid;
        }

        rules.Save(corporationId, new BuybackRules(share, fields.Allowed, fields.Blocked));

        return "";
    }

    private static string NameOf(int groupId, IReadOnlyDictionary<int, string> names)
    {
        return names.GetValueOrDefault(groupId, groupId.ToString(CultureInfo.InvariantCulture));
    }
}
