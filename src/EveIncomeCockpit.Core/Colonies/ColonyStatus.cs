namespace EveIncomeCockpit.Core.Colonies;

/// <summary>
/// The extraction state of one colony at a moment: running extractors, expired ones and the next expiry. An extractor
/// without an expiry has never been started and counts as expired, because it produces nothing.
/// </summary>
public sealed record ColonyStatus(Colony Colony, int Running, int Expired, DateTimeOffset? NextExpiry)
{
    public ColonyState State => (Running, Expired) switch
    {
        ( > 0, _) => ColonyState.Extracting,
        (0, > 0) => ColonyState.Expired,
        _ => ColonyState.NoExtractor,
    };

    public static ColonyStatus Of(Colony colony, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(colony);

        var extractors = colony.Pins.Where(pin => pin.IsExtractor).ToList();
        var running = extractors.Where(pin => pin.ExpiryTime > now).ToList();

        return new ColonyStatus(colony, running.Count, extractors.Count - running.Count, running.Select(pin => pin.ExpiryTime).Min());
    }
}
