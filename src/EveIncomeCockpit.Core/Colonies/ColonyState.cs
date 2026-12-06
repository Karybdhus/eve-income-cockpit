namespace EveIncomeCockpit.Core.Colonies;

/// <summary>
/// Whether a colony still extracts. Without any extractor the colony is a pure factory planet fed from outside.
/// Ordered by urgency: expired colonies need the player first.
/// </summary>
public enum ColonyState
{
    Expired,
    Extracting,
    NoExtractor,
}
