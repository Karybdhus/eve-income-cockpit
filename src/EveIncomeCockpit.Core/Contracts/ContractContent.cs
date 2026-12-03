namespace EveIncomeCockpit.Core.Contracts;

/// <summary>
/// What kind of goods a contract carries, as the contract list shows it. Several kinds make it mixed.
/// </summary>
public enum ContractContent
{
    Ore,
    Ice,
    PlanetaryGoods,
    Ships,
    Salvage,
    Blueprints,
    Hacking,

    /// <summary>Combat drops: modules, charges, drones, implants, subsystems and fighters.</summary>
    Loot,

    /// <summary>Every other CCP category, such as skills, structures or plain commodities.</summary>
    Other,

    Mixed,
}
