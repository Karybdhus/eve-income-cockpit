namespace EveIncomeCockpit.Core.Colonies;

/// <summary>
/// All colonies at a moment: their states, the next extractor expiry and what their storage held at each colony's
/// last update. Stored units are wealth, never income: PI earns only when a product is sold.
/// </summary>
public sealed record ColonyOverview(IReadOnlyList<ColonyStatus> Colonies, IReadOnlyDictionary<int, long> StoredByType)
{
    public int RunningExtractors => Colonies.Sum(status => status.Running);

    public int ExpiredExtractors => Colonies.Sum(status => status.Expired);

    public DateTimeOffset? NextExpiry => Colonies.Select(status => status.NextExpiry).Where(expiry => expiry is not null).Min();

    public static ColonyOverview Of(IReadOnlyList<Colony> colonies, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(colonies);

        var statuses = colonies.Select(colony => ColonyStatus.Of(colony, now))
            .OrderBy(status => status.State)
            .ThenBy(status => status.NextExpiry ?? DateTimeOffset.MaxValue)
            .ToList();
        var stored = colonies.SelectMany(colony => colony.Pins)
            .SelectMany(pin => pin.Contents)
            .GroupBy(content => content.TypeId)
            .ToDictionary(group => group.Key, group => group.Sum(content => content.Amount));

        return new ColonyOverview(statuses, stored);
    }
}
