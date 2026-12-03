namespace EveIncomeCockpit.Core.Trading;

/// <summary>
/// What a market sale was, by the lots it used up.
/// </summary>
public enum SaleKind
{
    /// <summary>Every unit came from a market or contract purchase.</summary>
    Trade,

    /// <summary>Every unit was opening stock: only the difference to its opening value is profit or loss.</summary>
    OpeningStock,

    /// <summary>Every unit was a confirmed drop: the whole price minus fees is profit.</summary>
    Drop,

    /// <summary>The units came from lots of different origins.</summary>
    Mixed,

    /// <summary>Some units have no lot or no known cost, so the profit is unknown.</summary>
    UnknownBasis,
}
