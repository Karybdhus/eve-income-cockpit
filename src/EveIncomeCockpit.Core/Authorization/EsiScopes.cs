namespace EveIncomeCockpit.Core.Authorization;

/// <summary>
/// Every ESI scope the app may request. Each must be enabled on the EVE app registration.
/// </summary>
public static class EsiScopes
{
    public const string Wallet = "esi-wallet.read_character_wallet.v1";
    public const string Contracts = "esi-contracts.read_character_contracts.v1";
    public const string Mining = "esi-industry.read_character_mining.v1";
    public const string IndustryJobs = "esi-industry.read_character_jobs.v1";
    public const string MarketOrders = "esi-markets.read_character_orders.v1";
    public const string Assets = "esi-assets.read_assets.v1";
    public const string Blueprints = "esi-characters.read_blueprints.v1";
    public const string Skills = "esi-skills.read_skills.v1";
    public const string Standings = "esi-characters.read_standings.v1";

    // ESI names it "manage", but the app only uses GET endpoints.
    public const string Planets = "esi-planets.manage_planets.v1";

    public const string Loyalty = "esi-characters.read_loyalty.v1";

    public const string Structures = "esi-universe.read_structures.v1";

    public const string CorporationRoles = "esi-characters.read_corporation_roles.v1";
    public const string CorporationWallets = "esi-wallet.read_corporation_wallets.v1";
    public const string CorporationDivisions = "esi-corporations.read_divisions.v1";
    public const string CorporationContracts = "esi-contracts.read_corporation_contracts.v1";
}
