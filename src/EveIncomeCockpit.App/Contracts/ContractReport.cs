using System.Globalization;

using EveIncomeCockpit.App.Provenance;
using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Trading;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Buyback;
using EveIncomeCockpit.Infrastructure.Characters;

namespace EveIncomeCockpit.App.Contracts;

/// <summary>
/// Loads the contract page for a period: contracts issued or paid in it plus every one still open,
/// with the payments proven in the period and the value offered now.
/// </summary>
public sealed class ContractReport(ContractBook book, ProvenanceBook provenance, CharacterStore characters, AssetModuleStores stores, AppraisalStore appraisals, TimeProvider clock)
{
    public TimeProvider Clock => clock;

    /// <summary>Oldest and newest stored contract, for the month list.</summary>
    public (DateTimeOffset Oldest, DateTimeOffset Newest)? StoredRange()
    {
        return book.IssuedRange();
    }

    public void SetPurpose(long contractId, ContractPurpose? purpose)
    {
        book.SetPurpose(contractId, purpose);
    }

    public ContractReportResult Load(ReportingPeriod period)
    {
        ArgumentNullException.ThrowIfNull(period);

        var known = characters.List();
        var own = known.Select(character => long.Parse(character.CharacterId, CultureInfo.InvariantCulture)).ToHashSet();
        var names = known.ToDictionary(character => character.CharacterId, character => character.Name);
        var ledger = book.Load(own, provenance.Load(own).CoverBySale.GetValueOrDefault);
        var now = clock.GetUtcNow();

        var rows = new ContractRows(ledger, own, names, stores.Types.All(), stores.Prices.Book(), appraisals.All(), now);
        var shown = ledger.Views
            .Where(view => IsInPeriod(view, period) || ContractPending.IsPending(view, own, now))
            .Select(rows.Row)
            .OrderByDescending(row => row.Issued)
            .ToList();

        return new ContractReportResult(shown, Totals(shown, ledger, own, period));
    }

    private static bool IsInPeriod(ContractView view, ReportingPeriod period)
    {
        var paidAt = view.Payment?.Entry?.Date;

        return period.Contains(view.Contract.DateIssued) || (paidAt is { } paid && period.Contains(paid));
    }

    private static ContractTotals Totals(List<ContractListRow> rows, ContractLedger ledger, IReadOnlySet<long> own, ReportingPeriod period)
    {
        var paidInPeriod = ledger.Views
            .Where(view => view.Payment?.Entry is { } entry && period.Contains(entry.Date))
            .ToDictionary(view => view.Contract.ContractId, view => view.Payment!.Entry!.Amount ?? 0m);
        var couriers = CourierCosts.Of(ledger.Views, own).Where(courier => period.Contains(courier.At)).ToList();
        var sales = rows.Where(row => row.Purpose is ContractPurpose.Buyback or ContractPurpose.Sale).ToList();

        return new ContractTotals(
            sales.Where(row => paidInPeriod.ContainsKey(row.ContractId)).Sum(row => paidInPeriod[row.ContractId]),
            sales.Where(row => row.IsPending).Sum(row => row.Amount ?? 0m),
            rows.Where(row => row.Purpose == ContractPurpose.Courier && row.Category == IncomeCategory.Service && paidInPeriod.ContainsKey(row.ContractId))
                .Sum(row => paidInPeriod[row.ContractId]),
            ledger.Fees.Where(fee => period.Contains(fee.At)).Sum(fee => fee.Amount),
            couriers.Sum(courier => courier.RewardPaid),
            couriers.Sum(courier => courier.CollateralReceived),
            rows.Count(row => row.IsPending),
            rows.Count(row => row.IsPaymentConflict),
            rows.Count(row => row.ItemsUnknown));
    }
}
