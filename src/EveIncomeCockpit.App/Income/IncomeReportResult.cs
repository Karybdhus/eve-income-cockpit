using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.App.Income;

/// <summary>
/// The income of one period: the summary per category, every journal entry with its classification,
/// and the figures the summary tiles show.
/// </summary>
public sealed record IncomeReportResult(ReportingPeriod Period, IncomeSummary Summary, IReadOnlyList<ClassifiedEntry> Entries)
{
    public decimal FeesAndTaxes { get; init; }

    /// <summary>Part of the trading profit from selling opening stock without a known purchase price.</summary>
    public decimal ProfitFromOpeningStock { get; init; }

    public IReadOnlyList<UnassignedGroup> UnassignedByType { get; init; } = [];

    /// <summary>Sum of the latest stored balance of every character; null if none is known yet.</summary>
    public decimal? WalletBalance { get; init; }

    public int CharacterCount { get; init; }

    public DateTimeOffset? LastCompleteSync { get; init; }
}
