using System.Globalization;

using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Incursions;
using EveIncomeCockpit.Core.Loyalty;
using EveIncomeCockpit.Core.Wallet;
using EveIncomeCockpit.Infrastructure.Characters;
using EveIncomeCockpit.Infrastructure.Loyalty;
using EveIncomeCockpit.Infrastructure.Wallet;

namespace EveIncomeCockpit.App.Incursions;

/// <summary>
/// Loads the incursion page of a period: CONCORD's ISK payouts with their tax as the journal proves them, the sessions
/// they form, and the CONCORD loyalty points received according to the balance snapshots. Points are no income.
/// </summary>
public sealed class IncursionReport(WalletStore wallet, CharacterStore characters, LoyaltyStore loyalty, TimeProvider clock)
{
    public TimeProvider Clock => clock;

    public (DateTimeOffset Oldest, DateTimeOffset Newest)? StoredRange()
    {
        return wallet.JournalRange();
    }

    public IncursionReportResult Load(ReportingPeriod period)
    {
        ArgumentNullException.ThrowIfNull(period);

        var known = characters.List();
        var own = known.Select(character => long.Parse(character.CharacterId, CultureInfo.InvariantCulture)).ToHashSet();
        var names = known.ToDictionary(character => long.Parse(character.CharacterId, CultureInfo.InvariantCulture), character => character.Name);
        var payouts = IncursionPayouts.Of(wallet.Journal(period.From, period.To).Select(entry => (entry, JournalClassifier.Classify(entry, own))));
        var snapshots = loyalty.All();
        var receipts = LoyaltyInflow.Of(snapshots, LoyaltyInflow.Concord).Where(receipt => period.Contains(receipt.At)).ToList();

        return new IncursionReportResult(
            payouts.Select(payout => new IncursionPayoutRow(payout, names.GetValueOrDefault(payout.CharacterId, ""))).ToList(),
            IncursionSession.Of(payouts),
            ByDay(payouts.Select(payout => (payout.At, payout.Net))),
            ByDay(receipts.Select(receipt => (receipt.At, (decimal)receipt.Points))),
            snapshots.Count > 0 ? receipts.Sum(receipt => receipt.Points) : null,
            snapshots.Count > 0 ? LoyaltyInflow.CurrentBalance(snapshots, LoyaltyInflow.Concord) : null);
    }

    private List<(DateOnly Day, decimal Value)> ByDay(IEnumerable<(DateTimeOffset At, decimal Value)> values)
    {
        return values
            .GroupBy(item => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(item.At, clock.LocalTimeZone).DateTime))
            .OrderBy(group => group.Key)
            .Select(group => (group.Key, group.Sum(item => item.Value)))
            .ToList();
    }
}
