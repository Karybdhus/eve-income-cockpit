using System.Globalization;

using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Core.Wallet;
using EveIncomeCockpit.Infrastructure.Esi;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.Infrastructure.Wallet;

/// <summary>
/// Market transactions, read newest first with the from_id cursor. It stops at an empty page, at a page
/// that only repeats the cursor entry, or once it reaches history already stored. A page that jumps back
/// to newer ids is an error, never a silent restart.
/// The pages are saved together once the walk ends: the newest stored id is where the next walk stops, so saving
/// the newest pages of a walk that fails later would hide the older rest from every later walk.
/// </summary>
public sealed class WalletTransactionSource(WalletStore store) : ISyncSource
{
    // Far beyond what ESI keeps; a safety stop against a cursor that never ends.
    private const int MaxPages = 100;

    public string Id => "wallet-transactions";

    public DataModule OwningModule => DataModule.Income;

    public IReadOnlyList<string> RequiredScopes { get; } = [EsiScopes.Wallet];

    public async Task<SyncSourceResult> RunAsync(SyncSourceContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var owner = context.EveId;
        var knownNewest = store.NewestTransactionId(context.CharacterId);
        var read = new List<WalletTransaction>();
        long? cursor = null;

        for (var page = 0; page < MaxPages; page++)
        {
            var rows = await ReadPageAsync(context, owner, cursor, cancellationToken).ConfigureAwait(false);
            var oldest = OldestNewId(rows, cursor);

            if (oldest is null)
            {
                return Saved(read, SyncSourceResult.Complete);
            }

            read.AddRange(rows);

            if (knownNewest is { } known && oldest <= known)
            {
                return Saved(read, SyncSourceResult.Complete);
            }

            cursor = oldest;
        }

        return Saved(read, SyncSourceResult.PartialCoverage("Transaction history longer than expected; older entries were not read."));
    }

    private SyncSourceResult Saved(List<WalletTransaction> read, SyncSourceResult result)
    {
        store.SaveTransactions(read);

        return result;
    }

    private static async Task<IReadOnlyList<WalletTransaction>> ReadPageAsync(
        SyncSourceContext context,
        long owner,
        long? cursor,
        CancellationToken cancellationToken)
    {
        var request = new EsiRequest($"/characters/{context.CharacterId}/wallet/transactions", WalletRoutes.RateGroup, context.CharacterId)
        {
            Query = cursor is { } fromId
                ? new Dictionary<string, string> { ["from_id"] = fromId.ToString(CultureInfo.InvariantCulture) }
                : new Dictionary<string, string>(),
        };
        var response = await context.Esi.GetAsync(request, cancellationToken).ConfigureAwait(false);

        return EsiWalletJson.ParseTransactions(response.Body, owner);
    }

    /// <summary>
    /// The oldest id of a page, or null when the page brings nothing older than the cursor (end of history).
    /// The cursor itself may be repeated (inclusive end); anything newer than the cursor is an error.
    /// </summary>
    private static long? OldestNewId(IReadOnlyList<WalletTransaction> rows, long? cursor)
    {
        if (rows.Count == 0)
        {
            return null;
        }

        if (cursor is { } fromId && rows.Any(row => row.TransactionId > fromId))
        {
            throw new SyncImportException("Transaction cursor went backwards; retry later.");
        }

        var oldest = rows.Min(row => row.TransactionId);

        return cursor is { } previous && oldest >= previous ? null : oldest;
    }
}
