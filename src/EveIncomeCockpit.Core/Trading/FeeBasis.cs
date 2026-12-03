namespace EveIncomeCockpit.Core.Trading;

/// <summary>
/// What a character's market fees depend on: the active levels of Broker Relations, Advanced Broker Relations
/// and Accounting, and the raw NPC standings. The standings are a complete snapshot, so a corporation or faction
/// missing from it is neutral (0), not unknown. Formulas as in the EVE University trading guide, rule version
/// 2026-11-11.
/// </summary>
public sealed record FeeBasis(int BrokerRelations, int AdvancedBrokerRelations, int Accounting, IReadOnlyDictionary<long, decimal> Standings)
{
    public const int BrokerRelationsSkill = 3446;
    public const int AdvancedBrokerRelationsSkill = 16597;
    public const int AccountingSkill = 16622;

    /// <summary>Broker fee rate at an NPC station: 3 % − 0.3 % per Broker Relations level − 0.03 % per faction and 0.02 % per corporation standing point.</summary>
    public decimal NpcBrokerRate(StationOwner owner)
    {
        ArgumentNullException.ThrowIfNull(owner);

        var faction = owner.FactionId is { } factionId ? Standings.GetValueOrDefault(factionId) : 0m;
        var corporation = Standings.GetValueOrDefault(owner.CorporationId);

        return 0.03m - 0.003m * BrokerRelations - 0.0003m * faction - 0.0002m * corporation;
    }

    /// <summary>Sales tax rate: 7.5 % less 11 % of it per Accounting level.</summary>
    public decimal SalesTaxRate => 0.075m * (1m - 0.11m * Accounting);

    /// <summary>Share of the broker fee waived on the existing order value when a price changes: 50 % + 6 % per level.</summary>
    public decimal RelistDiscount => 0.5m + 0.06m * AdvancedBrokerRelations;
}
