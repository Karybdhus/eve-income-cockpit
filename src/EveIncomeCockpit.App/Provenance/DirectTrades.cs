using System.Globalization;

using EveIncomeCockpit.Core.Provenance;
using EveIncomeCockpit.Core.Wallet;
using EveIncomeCockpit.Infrastructure.Provenance;

namespace EveIncomeCockpit.App.Provenance;

/// <summary>
/// Direct trades from the wallet journal. Between own characters they move goods like an internal contract, read
/// from the asset scans around them; ISK paid to someone else buys what showed up unexplained right after it.
/// Several trades of one pair between the same scans are one move.
/// </summary>
public sealed class DirectTrades(ProvenanceSourceStore scans, IReadOnlyList<JournalEntry> journal, IReadOnlySet<long> ownCharacterIds)
{
    private const string RefType = "player_trading";

    public IReadOnlyList<ItemMove> Moves()
    {
        var seen = new HashSet<(long, long, DateTimeOffset, DateTimeOffset, DateTimeOffset, DateTimeOffset)>();
        var moves = new List<ItemMove>();

        foreach (var (at, first, second) in BetweenOwnCharacters())
        {
            if (scans.StockAround(Id(first), at) is not { } firstStock || scans.StockAround(Id(second), at) is not { } secondStock)
            {
                continue;
            }

            if (seen.Add((first, second, firstStock.Before, firstStock.After, secondStock.Before, secondStock.After)))
            {
                moves.AddRange(DirectTradeMoves.Between(first, firstStock, second, secondStock, at));
            }
        }

        return moves;
    }

    /// <summary>The moves between characters of different pools, as transfers of their lots.</summary>
    public static IEnumerable<LotTransfer> Transfers(IEnumerable<ItemMove> moves, LotPools pools)
    {
        ArgumentNullException.ThrowIfNull(moves);
        ArgumentNullException.ThrowIfNull(pools);

        return moves
            .Where(move => pools.Of(move.From) != pools.Of(move.To))
            .Select(move => new LotTransfer(
                string.Create(CultureInfo.InvariantCulture, $"trade:{move.At.UtcTicks}:{move.From}:{move.TypeId}"), move.TypeId, move.Quantity, move.At, pools.Of(move.From), pools.Of(move.To)));
    }

    /// <summary>ISK an own character paid to someone else in a direct trade.</summary>
    public IEnumerable<(DateTimeOffset At, decimal Paid)> Payments()
    {
        return journal
            .Where(entry => entry.RefType == RefType && entry.Amount < 0m && !(IsOwn(entry.FirstPartyId) && IsOwn(entry.SecondPartyId)))
            .Select(entry => (entry.Date, -entry.Amount!.Value));
    }

    private IEnumerable<(DateTimeOffset At, long First, long Second)> BetweenOwnCharacters()
    {
        return journal
            .Where(entry => entry.RefType == RefType && entry.FirstPartyId != entry.SecondPartyId && IsOwn(entry.FirstPartyId) && IsOwn(entry.SecondPartyId))
            .Select(entry => (entry.Date, entry.FirstPartyId!.Value, entry.SecondPartyId!.Value))
            .Distinct()
            .OrderBy(trade => trade.Date);
    }

    private bool IsOwn(long? characterId)
    {
        return characterId is { } id && ownCharacterIds.Contains(id);
    }

    private static string Id(long characterId)
    {
        return characterId.ToString(CultureInfo.InvariantCulture);
    }
}
