using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Wallet;
using EveIncomeCockpit.Infrastructure.Storage;
using EveIncomeCockpit.Infrastructure.Storage.Migrations;
using EveIncomeCockpit.Infrastructure.Wallet;
using EveIncomeCockpit.Tests.Storage;

using static EveIncomeCockpit.Tests.Wallet.Journal;

namespace EveIncomeCockpit.Tests.Income;

public sealed class ManualAssignmentTests : IDisposable
{
    private readonly TemporaryDatabase _database = new();
    private readonly AssignmentStore _store;

    public ManualAssignmentTests()
    {
        var clock = new FixedTimeProvider();
        new DatabaseMigrator(MigrationCatalog.All, new DatabaseBackup(clock)).Migrate(_database.FilePath);
        _store = new AssignmentStore(_database.FilePath, clock);
    }

    [Fact]
    public void A_loan_is_neither_income_nor_open()
    {
        var loan = Entry("player_donation", 3_000_000_000m, id: 1, firstParty: 99, secondParty: 1);

        var summary = Summarize([loan], ManualAssignment.NotIncome(AssignmentKind.LoanReceived));

        Assert.Equal(0m, summary.Unassigned);
        Assert.Equal(0m, summary.KnownTotal);
    }

    [Fact]
    public void A_ship_replacement_makes_up_for_a_loss_and_is_no_income_and_stays_stored()
    {
        var srp = Entry("corporation_account_withdrawal", 450_000_000m, id: 1, firstParty: 99, secondParty: 1);
        _store.Assign(1, 1, ManualAssignment.NotIncome(AssignmentKind.ShipReplacement));

        var summary = Summarize([srp], ManualAssignment.NotIncome(AssignmentKind.ShipReplacement));

        Assert.Equal(0m, summary.Unassigned);
        Assert.Equal(0m, summary.KnownTotal);
        Assert.Equal(AssignmentKind.ShipReplacement, Assert.Single(_store.All()).Value.Kind);
    }

    [Fact]
    public void A_payment_assigned_as_income_counts_in_its_category()
    {
        var buyback = Entry("contract_price_payment_corp", 4_000_000m, id: 1, firstParty: 99, secondParty: 1);

        var summary = Summarize([buyback], ManualAssignment.AsIncome(IncomeCategory.Mining));

        Assert.Equal(4_000_000m, summary.Known[IncomeCategory.Mining]);
        Assert.Equal(0m, summary.Unassigned);
    }

    [Fact]
    public void An_escalation_sale_counts_as_ratting_and_stays_stored_as_its_own_kind()
    {
        var sale = Entry("player_donation", 250_000_000m, id: 1, firstParty: 99, secondParty: 1);
        _store.Assign(1, 1, ManualAssignment.EscalationSale());

        var summary = Summarize([sale], ManualAssignment.EscalationSale());

        Assert.Equal(250_000_000m, summary.Known[IncomeCategory.Ratting]);
        Assert.Equal(0m, summary.Unassigned);
        Assert.Equal(ManualAssignment.EscalationSale(), Assert.Single(_store.All()).Value);
    }

    [Fact]
    public void Income_always_needs_a_category()
    {
        Assert.Throws<ArgumentException>(() => ManualAssignment.NotIncome(AssignmentKind.Income));
        Assert.Throws<ArgumentException>(() => ManualAssignment.NotIncome(AssignmentKind.EscalationSale));
    }

    [Fact]
    public void Assignments_are_stored_replaced_and_removed()
    {
        _store.Assign(1, 10, ManualAssignment.NotIncome(AssignmentKind.Gift));
        _store.Assign(1, 10, ManualAssignment.AsIncome(IncomeCategory.Loot));
        _store.Assign(2, 11, ManualAssignment.NotIncome(AssignmentKind.LoanRepayment));
        _store.Remove(2, 11);

        var all = _store.All();

        Assert.Single(all);
        Assert.Equal(ManualAssignment.AsIncome(IncomeCategory.Loot), all[(1, 10)]);
    }

    public void Dispose()
    {
        _database.Dispose();
    }

    private static IncomeSummary Summarize(JournalEntry[] entries, ManualAssignment assignment)
    {
        var shares = entries.Select(entry => (entry, WalletIncome.SharesOf(entry, JournalClassifier.Classify(entry, Own), assignment))).ToList();

        return WalletIncome.Summarize(shares);
    }
}
