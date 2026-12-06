using EveIncomeCockpit.Core.Industry;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.Infrastructure.Industry;

/// <summary>
/// ESI's job status words, used unchanged in the database.
/// </summary>
internal static class IndustryJobCodes
{
    private static readonly Dictionary<string, IndustryJobStatus> Statuses = new(StringComparer.Ordinal)
    {
        ["active"] = IndustryJobStatus.Active,
        ["paused"] = IndustryJobStatus.Paused,
        ["ready"] = IndustryJobStatus.Ready,
        ["delivered"] = IndustryJobStatus.Delivered,
        ["cancelled"] = IndustryJobStatus.Cancelled,
        ["reverted"] = IndustryJobStatus.Reverted,
    };

    public static IndustryJobStatus ParseStatus(string code)
    {
        return Statuses.TryGetValue(code, out var status) ? status : throw new SyncImportException("Industry job with an unknown status.");
    }

    public static string Code(IndustryJobStatus status)
    {
        return Statuses.Single(pair => pair.Value == status).Key;
    }
}
