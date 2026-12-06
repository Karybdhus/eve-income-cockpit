using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.Core.Income;

/// <summary>
/// Fees and taxes the journal measures directly: broker fees (less GM refunds), sales tax, POCO tax and industry fees.
/// Bounty taxes are already part of the ratting net and are not counted again here.
/// </summary>
public static class WalletCosts
{
    private static readonly HashSet<JournalCategory> Fees =
    [
        JournalCategory.BrokerFee, JournalCategory.FeeRefund, JournalCategory.SalesTax, JournalCategory.PocoTax, JournalCategory.IndustryFee,
    ];

    /// <summary>The sum of measured fees in the period, as a negative amount.</summary>
    public static decimal FeesAndTaxes(IEnumerable<(JournalEntry Entry, JournalClassification Classification)> period)
    {
        ArgumentNullException.ThrowIfNull(period);

        return period
            .Where(item => item.Classification.Quality == EvidenceQuality.Measured && Fees.Contains(item.Classification.Category))
            .Sum(item => item.Entry.Amount ?? 0m);
    }
}
