using EveIncomeCockpit.App.Contracts;
using EveIncomeCockpit.Core.Buyback;
using EveIncomeCockpit.Core.Contracts;

namespace EveIncomeCockpit.App.Buyback;

/// <summary>A corporation with buyback contracts; only a finance role shows every member's contracts.</summary>
public sealed record BuybackCorporation(long CorporationId, string Name, bool SeesAll);

/// <summary>One item exchange to a corporation with its check.</summary>
public sealed record BuybackRow(
    long ContractId, long CorporationId, string Issuer, string Location, DateTimeOffset Expires, bool Urgent, bool IsOpen, decimal? Price,
    AppraisalLink Link, AppraisalQuote? Quote, BuybackVerdict Verdict)
{
    /// <summary>When the oldest Jita buy price this check used was read; null when Janice was the basis.</summary>
    public DateTimeOffset? JitaPricesAt { get; init; }

    /// <summary>The contract itself and its item lines with today's value, for the summary next to the table.</summary>
    public required Contract Contract { get; init; }

    public required IReadOnlyList<ContractDetailItem> Items { get; init; }
}

/// <summary>The buyback page of the chosen corporation.</summary>
public sealed record BuybackReportResult(
    IReadOnlyList<BuybackCorporation> Corporations, BuybackCorporation? Selected, BuybackRules Rules, IReadOnlyList<BuybackRow> Rows, bool HasKey)
{
    /// <summary>Listed contracts with one link whose appraisal was not read yet.</summary>
    public int Unchecked => Rows.Count(row => row.Link.Code is not null && row.Quote is null);

    /// <summary>The oldest Jita buy price used on this page, so the user sees how current the own check is.</summary>
    public DateTimeOffset? JitaPricesAt => Rows.Select(row => row.JitaPricesAt).Where(at => at is not null).Min();
}
