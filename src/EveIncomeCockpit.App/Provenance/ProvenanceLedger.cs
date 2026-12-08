using EveIncomeCockpit.App.Industry;
using EveIncomeCockpit.Core.Colonies;
using EveIncomeCockpit.Core.Provenance;
using EveIncomeCockpit.Core.Trading;
using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.App.Provenance;

/// <summary>
/// The origin picture of all characters as one whole: every lot, every sale with the lots it used, the lots
/// still unused, the market sales by transaction, when the order each transaction filled was placed, the listing fees by transaction, and the unexplained
/// rises of watched item types that still wait for the user's decision.
/// </summary>
public sealed record ProvenanceLedger(
    IReadOnlyList<Acquisition> Lots,
    IReadOnlyDictionary<string, DisposalCover> CoverBySale,
    IReadOnlyList<Acquisition> Remaining,
    IReadOnlyList<WalletTransaction> MarketSales,
    IReadOnlyDictionary<(long Owner, long TransactionId), DateTimeOffset> OrderPlacedByTransaction,
    ListingFeeSplit ListingFees,
    IReadOnlyList<DropCandidate> OpenDropCandidates)
{
    /// <summary>The industry jobs with their costing facts and the steps they added to FIFO.</summary>
    public IndustrySteps Industry { get; init; } = IndustrySteps.None;

    /// <summary>Bought planetary goods no industry job used: a cost of planetary industry on the day they were bought.</summary>
    public IReadOnlyList<PlanetaryPurchase> PlanetaryPurchases { get; init; } = [];

    public static string MarketSaleId(WalletTransaction sale)
    {
        ArgumentNullException.ThrowIfNull(sale);

        return "tx:" + sale.TransactionId.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }
}
