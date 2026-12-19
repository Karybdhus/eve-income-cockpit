using EveIncomeCockpit.Core.Incursions;

namespace EveIncomeCockpit.Core.Wallet;

/// <summary>
/// Classifies a journal entry by fixed rules; the first matching rule wins. Anything no rule covers stays
/// unclassified and unknown, never "miscellaneous" income. Signs are checked: a fee must be a payment,
/// a bounty must be a receipt, otherwise the entry is unvalidated.
/// </summary>
public static class JournalClassifier
{
    private static readonly HashSet<string> BountyTaxes = ["bounty_prize_corporation_tax", "npc_bounty_security_tax"];

    private static readonly HashSet<string> Transfers =
    [
        "player_donation", "corporation_account_withdrawal", "corporation_payment", "contract_price", "contract_price_payment_corp",
    ];

    // Money parked in or returned from a contract (collateral, reward deposit): it changes hands, not wealth.
    private static readonly HashSet<string> ContractEscrows =
    [
        "contract_collateral", "contract_collateral_refund", "contract_reward_deposited", "contract_reward_refund",
        "contract_deposit", "contract_deposit_refund",
    ];

    // The SCC surcharge is booked with the broker fee of an order placed in a structure.
    private static readonly HashSet<string> BrokerFees = ["brokers_fee", "contract_brokers_fee", "market_provider_tax"];

    private static readonly HashSet<string> SalesTaxes = ["transaction_tax", "contract_sales_tax", "contract_deposit_sales_tax"];

    private static readonly HashSet<string> PocoTaxes = ["planetary_import_tax", "planetary_export_tax"];

    private static readonly HashSet<string> IndustryFees =
    [
        "manufacturing", "reaction", "copying", "industry_job_tax", "industry_security_tax", "factory_slot_rental_fee",
        "researching_material_productivity", "researching_time_productivity", "researching_technology", "reverse_engineering",
    ];

    private static readonly Func<JournalEntry, IReadOnlySet<long>, JournalClassification?>[] Rules =
    [
        (entry, own) => Ess(entry, own),
        (entry, _) => Bounty(entry),
        (entry, own) => Transfer(entry, own),
        (entry, _) => ContractEscrow(entry),
        (entry, _) => MarketEscrow(entry),
        (entry, _) => entry.RefType == "lp_store" ? JournalClassification.Measured(JournalCategory.LoyaltyStorePayment) : null,
        (entry, own) => Freelance(entry, own),
        (entry, _) => IncursionRewards.Classify(entry),
        (entry, _) => NpcRewards.Classify(entry),
        (entry, own) => Market(entry, own),
        (entry, _) => ProductionFee(entry),
        (entry, _) => CorporationTax(entry),
    ];

    /// <param name="entry">The journal entry.</param>
    /// <param name="ownCharacterIds">All characters of this user; transfers between them are internal.</param>
    public static JournalClassification Classify(JournalEntry entry, IReadOnlySet<long> ownCharacterIds)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(ownCharacterIds);

        foreach (var rule in Rules)
        {
            if (rule(entry, ownCharacterIds) is { } classification)
            {
                return classification;
            }
        }

        return JournalClassification.Unknown(JournalCategory.Unclassified);
    }

    private static JournalClassification? Ess(JournalEntry entry, IReadOnlySet<long> own)
    {
        if (entry.RefType != "ess_escrow_transfer")
        {
            return null;
        }

        var validated = IsReceipt(entry) && own.Contains(entry.OwnerCharacterId)
            && entry.ContextIdType == "system_id" && entry.ContextId is not null;

        return validated
            ? JournalClassification.Measured(JournalCategory.EssRealized)
            : JournalClassification.Partial(JournalCategory.EssUnvalidated);
    }

    // Bounty taxes are separate negative entries; the net is the sum of the deltas, never a second deduction.
    private static JournalClassification? Bounty(JournalEntry entry)
    {
        if (entry.RefType == "bounty_prizes")
        {
            return IsReceipt(entry)
                ? JournalClassification.Measured(JournalCategory.RattingBounty)
                : JournalClassification.Unknown(JournalCategory.BountyUnvalidated);
        }

        if (BountyTaxes.Contains(entry.RefType))
        {
            return IsPayment(entry)
                ? JournalClassification.Measured(JournalCategory.RattingTax)
                : JournalClassification.Unknown(JournalCategory.BountyTaxUnvalidated);
        }

        return null;
    }

    // Money between own characters is no income; from anyone else it needs more evidence before it counts.
    private static JournalClassification? Transfer(JournalEntry entry, IReadOnlySet<long> own)
    {
        if (!Transfers.Contains(entry.RefType))
        {
            return null;
        }

        var bothOwn = entry.FirstPartyId is { } first && own.Contains(first)
            && entry.SecondPartyId is { } second && own.Contains(second);

        if (bothOwn)
        {
            return JournalClassification.Measured(JournalCategory.InternalTransfer);
        }

        // Money the user gives a stranger directly is a donation, e.g. a tip for a courier (user, 2026-12-19).
        return entry.RefType == "player_donation" && entry.Amount < 0m
            ? JournalClassification.Measured(JournalCategory.DonationGiven)
            : JournalClassification.Unknown(JournalCategory.TransferUnresolved);
    }

    private static JournalClassification? ContractEscrow(JournalEntry entry)
    {
        return ContractEscrows.Contains(entry.RefType) ? JournalClassification.Measured(JournalCategory.ContractEscrow) : null;
    }

    // Buy-order escrow leaves the wallet when the order is placed and returns when it is cancelled or expires.
    private static JournalClassification? MarketEscrow(JournalEntry entry)
    {
        return entry.RefType == "market_escrow" ? JournalClassification.Measured(JournalCategory.MarketEscrow) : null;
    }

    private static JournalClassification? Freelance(JournalEntry entry, IReadOnlySet<long> own)
    {
        var owned = own.Contains(entry.OwnerCharacterId);

        return entry.RefType switch
        {
            "freelance_jobs_reward" => IsReceipt(entry) && owned
                ? JournalClassification.Measured(JournalCategory.FreelanceReward)
                : JournalClassification.Unknown(JournalCategory.FreelanceUnvalidated),
            "freelance_jobs_reward_corporation_tax" => IsPayment(entry) && owned
                ? JournalClassification.Measured(JournalCategory.FreelanceTax)
                : JournalClassification.Unknown(JournalCategory.FreelanceUnvalidated),
            _ => null,
        };
    }

    // A market entry is real money, but whether it is margin needs the transaction and the purchase price.
    private static JournalClassification? Market(JournalEntry entry, IReadOnlySet<long> own)
    {
        if (entry.RefType == "market_transaction")
        {
            return JournalClassification.Partial(JournalCategory.MarketTransaction);
        }

        var measuredPayment = IsPayment(entry) && own.Contains(entry.OwnerCharacterId);

        if (BrokerFees.Contains(entry.RefType))
        {
            return measuredPayment
                ? JournalClassification.Measured(JournalCategory.BrokerFee)
                : JournalClassification.Unknown(JournalCategory.FeeUnvalidated);
        }

        if (SalesTaxes.Contains(entry.RefType))
        {
            return measuredPayment
                ? JournalClassification.Measured(JournalCategory.SalesTax)
                : JournalClassification.Unknown(JournalCategory.FeeUnvalidated);
        }

        return null;
    }

    private static JournalClassification? ProductionFee(JournalEntry entry)
    {
        if (PocoTaxes.Contains(entry.RefType))
        {
            return JournalClassification.Measured(JournalCategory.PocoTax);
        }

        if (entry.RefType == "planetary_construction")
        {
            return IsPayment(entry)
                ? JournalClassification.Measured(JournalCategory.PlanetaryConstruction)
                : JournalClassification.Unknown(JournalCategory.FeeUnvalidated);
        }

        return IndustryFees.Contains(entry.RefType) ? JournalClassification.Measured(JournalCategory.IndustryFee) : null;
    }

    private static JournalClassification? CorporationTax(JournalEntry entry)
    {
        var isCorporationTax = entry.RefType.EndsWith("_corporation_tax", StringComparison.Ordinal)
            || entry.RefType == "corporate_reward_tax";

        return isCorporationTax ? JournalClassification.Partial(JournalCategory.CorporationTax) : null;
    }

    private static bool IsReceipt(JournalEntry entry)
    {
        return entry.Amount > 0m;
    }

    private static bool IsPayment(JournalEntry entry)
    {
        return entry.Amount < 0m;
    }
}
