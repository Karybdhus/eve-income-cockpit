using System.Globalization;

using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Incursions;
using EveIncomeCockpit.Core.Loyalty;
using EveIncomeCockpit.Infrastructure.Characters;
using EveIncomeCockpit.Infrastructure.Loyalty;
using EveIncomeCockpit.Infrastructure.Wallet;

namespace EveIncomeCockpit.App.Incursions;

/// <summary>
/// Loads the incursion page of a period: CONCORD's ISK payouts with their tax as the journal proves them and the CONCORD loyalty points received according to the balance snapshots and the detected store purchases. Points are no income.
/// </summary>
public sealed class IncursionReport(WalletStore wallet, CharacterStore characters, LoyaltyStore loyalty, Func<IReadOnlyList<StorePurchase>> storePurchases, TimeProvider clock)
{
    public TimeProvider Clock => clock;

    public (DateTimeOffset Oldest, DateTimeOffset Newest)? StoredRange()
    {
        return wallet.JournalRange();
    }

    public IncursionReportResult Load(ReportingPeriod period)
    {
        ArgumentNullException.ThrowIfNull(period);

        var names = characters.List().ToDictionary(character => long.Parse(character.CharacterId, CultureInfo.InvariantCulture), character => character.Name);
        var payouts = IncursionPayouts.Of(wallet.Journal(period.From, period.To));
        var snapshots = loyalty.All();
        var receipts = LoyaltyInflow.Of(snapshots, LoyaltyInflow.Concord, storePurchases()).Where(receipt => period.Contains(receipt.At)).ToList();

        return new IncursionReportResult(
            payouts.Select(payout => new IncursionPayoutRow(payout, names.GetValueOrDefault(payout.CharacterId, ""))).ToList(),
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
