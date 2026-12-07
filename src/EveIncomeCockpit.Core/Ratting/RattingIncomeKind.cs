namespace EveIncomeCockpit.Core.Ratting;

public enum RattingIncomeKind
{
    Bounty,
    BountyTax,
    Ess,
    Loot,

    /// <summary>Bought gate keys and filaments used up in sites, negative.</summary>
    ConsumedGoods,

    /// <summary>An escalation sold to another player, assigned by hand.</summary>
    EscalationSale,
}
