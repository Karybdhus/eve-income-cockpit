using System.Globalization;

using EveIncomeCockpit.App.Contracts;
using EveIncomeCockpit.App.Trading;
using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Trading;
using EveIncomeCockpit.Core.Wallet;
using EveIncomeCockpit.Infrastructure.Characters;
using EveIncomeCockpit.Infrastructure.Sync;
using EveIncomeCockpit.Infrastructure.Wallet;

namespace EveIncomeCockpit.App.Income;

/// <summary>
/// Loads the journal of a period, classifies every entry against the user's own characters and
/// summarises income, fees and unassigned money. Used by the overview and the income page.
/// </summary>
public sealed class IncomeReport(
    WalletStore wallet,
    CharacterStore characters,
    AssignmentStore assignments,
    SyncRunStore syncRuns,
    ContractBook contracts,
    TradingBook trading,
    TimeProvider clock)
{
    public TimeProvider Clock => clock;

    /// <summary>Oldest and newest stored journal date, for the month list.</summary>
    public (DateTimeOffset Oldest, DateTimeOffset Newest)? StoredRange()
    {
        return wallet.JournalRange();
    }

    public IncomeReportResult Load(ReportingPeriod period)
    {
        ArgumentNullException.ThrowIfNull(period);

        var known = characters.List();
        var ownIds = known.Select(character => long.Parse(character.CharacterId, CultureInfo.InvariantCulture)).ToHashSet();
        var names = known.ToDictionary(character => character.CharacterId, character => character.Name);

        var decided = assignments.All();
        ManualAssignment? AssignmentOf(JournalEntry entry) => decided.GetValueOrDefault((entry.OwnerCharacterId, entry.Id));

        var ledger = contracts.Load(ownIds);
        var entries = wallet.Journal(period.From, period.To)
            .Select(entry => new ClassifiedEntry(
                entry, JournalClassifier.Classify(entry, ownIds), NameOf(entry, names), AssignmentOf(entry), ledger.IncomeOf(entry)))
            .ToList();
        var shares = entries.Select(item => (item.Entry, item.Shares)).ToList();

        var balance = trading.Load(ownIds).BalanceOf(period);

        return new IncomeReportResult(period, WithTradeMargin(WalletIncome.Summarize(shares), balance), entries)
        {
            ProfitFromOpeningStock = balance.ProfitFromOpeningStock,
            FeesAndTaxes = WalletCosts.FeesAndTaxes(entries.Select(item => (item.Entry, item.Classification))),
            UnassignedByType = WalletIncome.UnassignedByType(shares),
            WalletBalance = TotalBalance(known),
            CharacterCount = known.Count(character => character.IsConnected),
            LastCompleteSync = known.Select(character => syncRuns.LastCompleteSync(character.CharacterId)).Max(),
        };
    }

    // Sale profits after tax, broker fees and cost basis, minus fees no sale carries and courier rewards. Drop
    // sales are loot. Without any market sale in the period trade income stays unknown instead of becoming 0.
    // Payments the user assigned to trading (such as a refunded fee) are added, never overwritten.
    private static IncomeSummary WithTradeMargin(IncomeSummary summary, TradingBalance balance)
    {
        if (balance.RevenueByKind.Count == 0)
        {
            return summary;
        }

        var known = new Dictionary<IncomeCategory, decimal>(summary.Known)
        {
            [IncomeCategory.TradeProfit] = summary.Known.GetValueOrDefault(IncomeCategory.TradeProfit) + balance.TradeProfit,
        };

        if (balance.RevenueByKind.ContainsKey(SaleKind.Drop))
        {
            known[IncomeCategory.Loot] = summary.Known.GetValueOrDefault(IncomeCategory.Loot) + balance.DropProfit;
        }

        return summary with { Known = known };
    }

    // Unknown when no character has a stored balance yet; a missing balance is never counted as 0.
    private decimal? TotalBalance(IReadOnlyList<CharacterRecord> known)
    {
        var balances = known.Select(character => wallet.LatestBalance(character.CharacterId)).Where(balance => balance is not null).ToList();

        return balances.Count == 0 ? null : balances.Sum();
    }

    private static string NameOf(JournalEntry entry, Dictionary<string, string> names)
    {
        var id = entry.OwnerCharacterId.ToString(CultureInfo.InvariantCulture);

        return names.TryGetValue(id, out var name) ? name : id;
    }
}
