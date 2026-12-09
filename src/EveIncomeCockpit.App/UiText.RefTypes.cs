namespace EveIncomeCockpit.App;

/// <summary>
/// Readable names of CCP's journal types. Types without a name here show CCP's own name.
/// </summary>
public static partial class UiText
{
    private static readonly Dictionary<string, (string German, string English)> RefTypeNames = new()
    {
        ["bounty_prizes"] = ("Kopfgeld", "Bounty"),
        ["ess_escrow_transfer"] = ("ESS-Auszahlung", "ESS payout"),
        ["agent_mission_reward"] = ("Missionsbelohnung", "Mission reward"),
        ["agent_mission_time_bonus_reward"] = ("Missions-Zeitbonus", "Mission time bonus"),
        ["market_escrow"] = ("Kauforder", "Buy order"),
        ["transaction_tax"] = ("Verkaufssteuer", "Sales tax"),
        ["brokers_fee"] = ("Maklergebühr", "Broker fee"),
        ["market_provider_tax"] = ("SCC-Zuschlag", "SCC surcharge"),
        ["contract_price_payment_corp"] = ("Vertragspreis (Corp)", "Contract price (corporation)"),
        ["contract_price"] = ("Vertragspreis", "Contract price"),
        ["contract_brokers_fee"] = ("Vertragsgebühr", "Contract fee"),
        ["player_donation"] = ("Spende", "Donation"),
        ["player_trading"] = ("Direkthandel", "Direct trade"),
        ["daily_goal_payouts"] = ("Tagesziel", "Daily goal"),
        ["planetary_export_tax"] = ("POCO-Exportsteuer", "POCO export tax"),
        ["planetary_import_tax"] = ("POCO-Importsteuer", "POCO import tax"),
        ["planetary_construction"] = ("Koloniebau", "Colony construction"),
        ["insurance"] = ("Versicherung", "Insurance"),
        ["corporation_account_withdrawal"] = ("Corp-Auszahlung", "Corporation withdrawal"),
        ["gm_cash_transfer"] = ("GM-Überweisung", "GM transfer"),
        ["office_rental_fee"] = ("Büromiete", "Office rent"),
        ["advertisement_listing_fee"] = ("Rekrutierungsanzeige", "Recruitment advert"),
        ["contract_brokers_fee_corp"] = ("Vertragsgebühr (Corp)", "Contract fee (corporation)"),
        ["project_discovery_reward"] = ("Project Discovery", "Project Discovery"),
        ["campaign_objective_isk_reward"] = ("Kampagnenbelohnung", "Campaign reward"),
        ["achievement_milestone_reward"] = ("Erfolgsbelohnung", "Achievement reward"),
        ["air_career_program_reward"] = ("Karriereprogramm", "Career program reward"),
        ["contract_reward_deposited"] = ("Kurierlohn hinterlegt", "Courier reward deposited"),
        ["industry_job_tax"] = ("Industriesteuer", "Industry job tax"),
        ["manufacturing"] = ("Fertigungsgebühr", "Manufacturing fee"),
        ["reprocessing_tax"] = ("Aufbereitungssteuer", "Reprocessing tax"),
        ["repair_bill"] = ("Reparatur", "Repair"),
        ["inheritance"] = ("Erbschaft", "Inheritance"),
        ["jump_clone_activation_fee"] = ("Klonsprung", "Jump clone activation"),
        ["jump_clone_installation_fee"] = ("Klon-Installation", "Jump clone installation"),
        ["skill_purchase"] = ("Skillkauf", "Skill purchase"),
    };

    /// <summary>A readable journal type; a market transaction says whether it was a sale or a purchase.</summary>
    public static string RefTypeName(string refType, decimal? amount = null)
    {
        ArgumentNullException.ThrowIfNull(refType);

        if (refType == "market_transaction")
        {
            return amount > 0m ? T("Marktverkauf", "Market sale") : T("Marktkauf", "Market purchase");
        }

        return RefTypeNames.TryGetValue(refType, out var name) ? T(name.German, name.English) : refType.Replace('_', ' ');
    }
}
