namespace EveIncomeCockpit.Core.Wallet;

/// <summary>
/// ISK the game itself pays for activities (daily goals, missions, milestones, career programs, Project Discovery,
/// events) with the taxes booked against them, and insurance payouts and premiums. All count as miscellaneous income;
/// only a receipt is a reward and only a payment is a tax, anything else stays unvalidated.
/// </summary>
public static class NpcRewards
{
    private static readonly HashSet<string> Rewards =
    [
        "daily_goal_payouts", "daily_challenge_reward", "agent_mission_reward", "agent_mission_time_bonus_reward", "air_career_program_reward",
        "achievement_category_milestone_reward", "achievement_milestone_reward", "campaign_objective_isk_reward", "corporate_reward_payout",
        "insurgency_corruption_contribution_reward", "insurgency_suppression_contribution_reward", "milestone_reward_payment",
        "opportunity_reward", "project_discovery_reward", "resource_wars_reward", "season_challenge_reward",
    ];

    private static readonly HashSet<string> Taxes =
    [
        "project_discovery_tax", "agent_mission_security_tax", "daily_goal_payouts_tax", "agent_mission_reward_corporation_tax",
        "agent_mission_time_bonus_reward_corporation_tax", "corporate_reward_tax",
    ];

    public static JournalClassification? Classify(JournalEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        if (entry.RefType == "insurance")
        {
            return entry.Amount is null or 0m
                ? JournalClassification.Unknown(JournalCategory.RewardUnvalidated)
                : JournalClassification.Measured(entry.Amount > 0m ? JournalCategory.NpcReward : JournalCategory.NpcRewardTax);
        }

        if (Rewards.Contains(entry.RefType))
        {
            return entry.Amount > 0m ? JournalClassification.Measured(JournalCategory.NpcReward) : JournalClassification.Unknown(JournalCategory.RewardUnvalidated);
        }

        if (Taxes.Contains(entry.RefType))
        {
            return entry.Amount < 0m ? JournalClassification.Measured(JournalCategory.NpcRewardTax) : JournalClassification.Unknown(JournalCategory.RewardUnvalidated);
        }

        return null;
    }
}
