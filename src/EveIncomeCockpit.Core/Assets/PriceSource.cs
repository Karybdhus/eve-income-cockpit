namespace EveIncomeCockpit.Core.Assets;

/// <summary>
/// Where a unit price comes from. The CCP average is only a fallback and is always labelled as such.
/// </summary>
public enum PriceSource
{
    JitaMidpoint,

    /// <summary>Only buy or only sell orders in Jita: that side is the estimate, ahead of the CCP average (user, 2026-12-09).</summary>
    JitaOneSide,
    CcpAverage,

    /// <summary>The lowest public contract offering a blueprint original at exactly its research level.</summary>
    ContractOffer,
}
