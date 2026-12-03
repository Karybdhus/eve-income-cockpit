namespace EveIncomeCockpit.Core.Contracts;

/// <summary>
/// What a contract means for the user. Only sales, buybacks and finished courier jobs can bring income.
/// </summary>
public enum ContractPurpose
{
    /// <summary>Items sold to the issuer's own corporation.</summary>
    Buyback,

    /// <summary>Items sold to anyone else.</summary>
    Sale,

    /// <summary>Items or money received for an ISK price paid by the user.</summary>
    Purchase,

    Courier,

    /// <summary>Both sides are the user's own characters: never income.</summary>
    Internal,

    /// <summary>Exchanges, auctions, loans and anything without clear direction.</summary>
    Other,
}
