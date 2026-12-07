using System.Globalization;

using EveIncomeCockpit.Core.Buyback;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Buyback;

namespace EveIncomeCockpit.App.Buyback;

/// <summary>A corporation's buyback rule as the form shows it: the percent and the group lists as English group names.</summary>
public sealed record BuybackRuleFields(string Percent, string Allowed, string Blocked);

/// <summary>
/// Turns a buyback rule into form fields and back. Groups are named as CCP names them in English; only groups of item
/// types the app has seen are known, so an unknown name is refused instead of silently dropped.
/// </summary>
public sealed class BuybackRuleText(BuybackRuleStore rules, ItemTypeStore types)
{
    public BuybackRuleFields Of(long corporationId)
    {
        var rule = rules.For(corporationId);
        var names = types.GroupNames();

        return new BuybackRuleFields(UiText.PercentNumber(rule.MaxShare), Names(rule.AllowedGroups, names), Names(rule.BlockedGroups, names));
    }

    /// <summary>Saves the rule when every field is valid; returns the problem otherwise, or an empty text.</summary>
    public string Save(long corporationId, BuybackRuleFields fields)
    {
        ArgumentNullException.ThrowIfNull(fields);

        var share = ShareOf(fields.Percent);
        var byName = types.GroupNames().GroupBy(group => group.Value, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First().Key, StringComparer.OrdinalIgnoreCase);
        var (allowed, unknownAllowed) = Resolve(fields.Allowed, byName);
        var (blocked, unknownBlocked) = Resolve(fields.Blocked, byName);
        var unknown = unknownAllowed.Concat(unknownBlocked).ToList();

        if (share is null)
        {
            return UiText.BuybackPercentInvalid;
        }

        if (unknown.Count > 0)
        {
            return UiText.UnknownGroups(unknown);
        }

        rules.Save(corporationId, new BuybackRules(share.Value, allowed, blocked));

        return "";
    }

    private static decimal? ShareOf(string percent)
    {
        var parsed = decimal.TryParse(percent.Trim().TrimEnd('%').Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value);
        var share = value / 100m;

        return parsed && BuybackRules.IsValidShare(share) ? share : null;
    }

    private static (HashSet<int> Groups, List<string> Unknown) Resolve(string text, Dictionary<string, int> byName)
    {
        var wanted = text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return (wanted.Where(byName.ContainsKey).Select(name => byName[name]).ToHashSet(), wanted.Where(name => !byName.ContainsKey(name)).ToList());
    }

    private static string Names(IEnumerable<int> groups, IReadOnlyDictionary<int, string> names)
    {
        return string.Join(", ", groups.Select(id => names.GetValueOrDefault(id, id.ToString(CultureInfo.InvariantCulture))).Order(StringComparer.CurrentCulture));
    }
}
