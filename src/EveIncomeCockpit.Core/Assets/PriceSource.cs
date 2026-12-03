namespace EveIncomeCockpit.Core.Assets;

/// <summary>
/// Where a unit price comes from. The CCP average is only a fallback and is always labelled as such.
/// </summary>
public enum PriceSource
{
    JitaMidpoint,
    CcpAverage,
}
