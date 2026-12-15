using EveIncomeCockpit.App.Industry;
using EveIncomeCockpit.Core.Colonies;
using EveIncomeCockpit.Core.Provenance;
using EveIncomeCockpit.Core.Trading;
using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.App.Provenance;

/// <summary>
/// The origin picture of all characters as one whole: every lot, every sale with the lots it used, the lots
/// still unused, the market sales by transaction, when the order each transaction filled was placed, the listing fees by transaction, and the unexplained
/// rises of watched item types the user marked as no drop.
/// </summary>
public sealed record ProvenanceLedger(
    IReadOnlyList<Acquisition> Lots,
    IReadOnlyDictionary<string, DisposalCover> CoverBySale,
    IReadOnlyList<Acquisition> Remaining,
    IReadOnlyList<WalletTransaction> MarketSales,
    IReadOnlyDictionary<(long Owner, long TransactionId), DateTimeOffset> OrderPlacedByTransaction,
    ListingFeeSplit ListingFees,
    IReadOnlyList<DropCandidate> RejectedDrops)
{
    /// <summary>The industry jobs with their costing facts and the steps they added to FIFO.</summary>
    public IndustrySteps Industry { get; init; } = IndustrySteps.None;

    /// <summary>The detected loyalty point store purchases with their costs.</summary>
    public StoreResults Store { get; init; } = StoreResults.None;

    /// <summary>The account levels of planetary goods: what was picked up from the colonies and brought back to them.</summary>
    public IReadOnlyList<AccountLevel> PlanetaryLevels { get; init; } = [];

    /// <summary>Bought planetary goods no industry job used: a cost of planetary industry on the day they were bought.</summary>
    public IReadOnlyList<PlanetaryPurchase> PlanetaryPurchases { get; init; } = [];

    public static string MarketSaleId(WalletTransaction sale)
    {
        ArgumentNullException.ThrowIfNull(sale);

        return "tx:" + sale.TransactionId.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }
}
