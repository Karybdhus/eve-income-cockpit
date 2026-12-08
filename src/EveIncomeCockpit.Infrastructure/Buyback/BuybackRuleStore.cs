using System.Globalization;

using EveIncomeCockpit.Core.Buyback;
using EveIncomeCockpit.Infrastructure.Storage;

namespace EveIncomeCockpit.Infrastructure.Buyback;

/// <summary>The buyback rule of each corporation; a corporation without a saved rule uses the default of 90 %.</summary>
public sealed class BuybackRuleStore(string databasePath)
{
    public BuybackRules For(long corporationId)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT max_share, allowed_groups, blocked_groups, tolerance FROM buyback_rules WHERE corporation_id = $corporation;";
        command.Parameters.AddWithValue("$corporation", corporationId);
        using var reader = command.ExecuteReader();

        return reader.Read()
            ? new BuybackRules(StoredValues.ParseDecimal(reader.GetString(0)), Groups(reader.GetString(1)), Groups(reader.GetString(2)))
            {
                Tolerance = StoredValues.ParseDecimal(reader.GetString(3)),
            }
            : BuybackRules.Default;
    }

    public void Save(long corporationId, BuybackRules rules)
    {
        ArgumentNullException.ThrowIfNull(rules);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT OR REPLACE INTO buyback_rules (corporation_id, max_share, allowed_groups, blocked_groups, tolerance) VALUES ($corporation, $share, $allowed, $blocked, $tolerance);";
        command.Parameters.AddWithValue("$corporation", corporationId);
        command.Parameters.AddWithValue("$share", StoredValues.Format(rules.MaxShare));
        command.Parameters.AddWithValue("$allowed", Text(rules.AllowedGroups));
        command.Parameters.AddWithValue("$blocked", Text(rules.BlockedGroups));
        command.Parameters.AddWithValue("$tolerance", StoredValues.Format(rules.Tolerance));
        command.ExecuteNonQuery();
    }

    private static HashSet<int> Groups(string text)
    {
        return text.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(id => int.Parse(id, CultureInfo.InvariantCulture)).ToHashSet();
    }

    private static string Text(IEnumerable<int> groups)
    {
        return string.Join(',', groups.Order().Select(id => id.ToString(CultureInfo.InvariantCulture)));
    }
}
