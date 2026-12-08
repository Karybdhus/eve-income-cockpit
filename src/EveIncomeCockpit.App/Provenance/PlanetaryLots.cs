using EveIncomeCockpit.App.Industry;
using EveIncomeCockpit.Core.Provenance;

namespace EveIncomeCockpit.App.Provenance;

/// <summary>
/// Bought planetary goods are lots that only industry jobs may use: a job that builds from them carries their price as
/// material cost, while every sale of planetary goods stays own production. They sit in a pool of their own, which
/// only the jobs' consumption and transfers of planetary goods reach.
/// </summary>
public sealed class PlanetaryLots(Func<int, bool> isPlanetary)
{
    private const string Prefix = "planetary:";

    public static bool IsReserved(Acquisition lot)
    {
        ArgumentNullException.ThrowIfNull(lot);

        return lot.Pool.StartsWith(Prefix, StringComparison.Ordinal);
    }

    public bool Holds(Acquisition lot)
    {
        ArgumentNullException.ThrowIfNull(lot);

        return isPlanetary(lot.TypeId);
    }

    public static Acquisition Reserve(Acquisition lot)
    {
        ArgumentNullException.ThrowIfNull(lot);

        return lot with { Pool = Prefix + lot.Pool };
    }

    public IndustrySteps ForJobs(IndustrySteps industry)
    {
        ArgumentNullException.ThrowIfNull(industry);

        var consumption = industry.Consumption
            .Select(use => isPlanetary(use.TypeId) ? use with { Pool = Prefix + use.Pool } : use)
            .ToList();

        return industry with { Consumption = consumption };
    }

    public IEnumerable<LotTransfer> ForTransfers(IEnumerable<LotTransfer> transfers)
    {
        ArgumentNullException.ThrowIfNull(transfers);

        return transfers.Select(transfer => isPlanetary(transfer.TypeId)
            ? transfer with { FromPool = Prefix + transfer.FromPool, ToPool = Prefix + transfer.ToPool }
            : transfer);
    }

    /// <summary>How many units of each bought lot the jobs used; a lot moved between characters counts for its purchase.</summary>
    public static IReadOnlyDictionary<string, long> UsedByJobs(IReadOnlyDictionary<string, DisposalCover> coverBySale, IndustrySteps industry)
    {
        ArgumentNullException.ThrowIfNull(coverBySale);
        ArgumentNullException.ThrowIfNull(industry);

        return industry.Consumption
            .Select(use => coverBySale.GetValueOrDefault(use.SaleId))
            .OfType<DisposalCover>()
            .SelectMany(cover => cover.Uses)
            .GroupBy(use => use.SourceId.Split('>')[0], StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Sum(use => use.Quantity), StringComparer.Ordinal);
    }
}
