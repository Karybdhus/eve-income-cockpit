namespace EveIncomeCockpit.Core.Wallet;

/// <summary>
/// How well a classification is backed by data.
/// </summary>
public enum EvidenceQuality
{
    /// <summary>Directly measured from the wallet.</summary>
    Measured,

    /// <summary>Real money, but its meaning needs more data (for example the matching transaction).</summary>
    Partial,

    /// <summary>Not enough evidence; never counted as income.</summary>
    Unknown,
}
