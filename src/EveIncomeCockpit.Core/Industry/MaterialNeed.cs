namespace EveIncomeCockpit.Core.Industry;

/// <summary>
/// How many units of one material a job consumes. EVE rounds the reduced amount to hundredths first (half away
/// from zero) and then up, and never goes below one unit per run.
/// </summary>
public static class MaterialNeed
{
    /// <param name="basePerRun">The recipe quantity for one run.</param>
    /// <param name="runs"></param>
    /// <param name="materialEfficiency">The blueprint's ME, 0 to 10; reactions have none and pass 0.</param>
    /// <param name="structureFactor">The facility's material factor, for example 0.94842 for a rigged Sotiyo.</param>
    public static long Of(long basePerRun, int runs, int materialEfficiency, decimal structureFactor)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(runs);
        ArgumentOutOfRangeException.ThrowIfNegative(materialEfficiency);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(materialEfficiency, 10);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(structureFactor);

        var reduced = basePerRun * runs * (100m - materialEfficiency) / 100m * structureFactor;
        var rounded = Math.Ceiling(Math.Round(reduced, 2, MidpointRounding.AwayFromZero));

        return Math.Max(runs, (long)rounded);
    }
}
