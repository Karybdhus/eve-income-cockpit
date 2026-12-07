namespace EveIncomeCockpit.Core.Buyback;

/// <summary>
/// The figures of a Janice appraisal: the raw buy value of the variant it was priced with (before its percentage), the
/// percentage the issuer chose, the market and when it expires. An appraisal never changes, so it is read once.
/// </summary>
public sealed record AppraisalQuote(string Code, decimal RawBuyValue, decimal PriceShare, int? MarketId, DateTimeOffset Expires)
{
    /// <summary>Janice's id of Jita 4-4, the market the buyback rule refers to.</summary>
    public const int JitaMarket = 2;
}
