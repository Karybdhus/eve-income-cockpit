using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.App.Income;

/// <summary>
/// A journal entry, how it was classified, the user's decision about it (if any) and which of the user's
/// characters it belongs to.
/// </summary>
public sealed record ClassifiedEntry(
    JournalEntry Entry,
    JournalClassification Classification,
    string CharacterName,
    ManualAssignment? Assignment = null)
{
    public IncomeCategory? Category => WalletIncome.CategoryOf(Classification, Assignment);

    public bool IsOpen => WalletIncome.IsUnassigned(Entry, Classification, Assignment);
}
