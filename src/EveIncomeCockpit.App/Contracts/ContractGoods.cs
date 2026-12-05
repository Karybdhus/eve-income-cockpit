using System.Globalization;

using EveIncomeCockpit.Core.Contracts;

namespace EveIncomeCockpit.App.Contracts;

/// <summary>
/// The goods paid item exchanges move across the account's border: a finished purchase brings its offered items
/// to the accepting own character, a paid sale or buyback takes them from the issuing one. Origin lots, opening
/// stock and the income rules all read them here, so they see the same contracts at the same moments.
/// </summary>
public static class ContractGoods
{
    public static IEnumerable<ContractView> Purchases(IEnumerable<ContractView> views)
    {
        ArgumentNullException.ThrowIfNull(views);

        return views.Where(view => view.Purpose == ContractPurpose.Purchase && view.Items is not null && IsFinished(view.Contract.Status));
    }

    public static IEnumerable<ContractView> Sales(IEnumerable<ContractView> views)
    {
        ArgumentNullException.ThrowIfNull(views);

        return views.Where(view => view.Purpose is ContractPurpose.Sale or ContractPurpose.Buyback && view.Items is not null
            && view.Payment?.Entry is not null);
    }

    /// <summary>Finished item exchanges between two own characters whose items are known: goods moved, no money earned.</summary>
    public static IEnumerable<ContractView> Internal(IEnumerable<ContractView> views)
    {
        ArgumentNullException.ThrowIfNull(views);

        return views.Where(view => view.Purpose == ContractPurpose.Internal && view.Items is not null && IsFinished(view.Contract.Status));
    }

    public static DateTimeOffset PurchasedAt(ContractView view)
    {
        ArgumentNullException.ThrowIfNull(view);

        return view.Contract.DateCompleted ?? view.Contract.DateIssued;
    }

    public static DateTimeOffset SoldAt(ContractView view)
    {
        ArgumentNullException.ThrowIfNull(view);

        return view.Payment?.Entry?.Date ?? throw new ArgumentException("An unpaid contract is no sale.", nameof(view));
    }

    public static IEnumerable<ContractItem> Offered(ContractView view)
    {
        ArgumentNullException.ThrowIfNull(view);

        return view.Items?.Where(item => item.IsIncluded) ?? [];
    }

    /// <summary>Every unit bought (positive) or sold (negative) through a contract, by the own character it belongs to.</summary>
    public static IReadOnlyList<CharacterItemFlow> Flows(IReadOnlyList<ContractView> views)
    {
        ArgumentNullException.ThrowIfNull(views);

        var bought = Purchases(views).SelectMany(view => Offered(view)
            .Select(item => new CharacterItemFlow(view.Contract.AcceptorId, item.TypeId, item.Quantity, PurchasedAt(view))));
        var sold = Sales(views).SelectMany(view => Offered(view)
            .Select(item => new CharacterItemFlow(view.Contract.IssuerId, item.TypeId, -item.Quantity, SoldAt(view))));

        return bought.Concat(sold).ToList();
    }

    /// <summary>The id of one contract line as a purchase lot, a sale or a transfer in the origin picture.</summary>
    public static string SaleId(long contractId, ContractItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        return string.Create(CultureInfo.InvariantCulture, $"contract:{contractId}:{item.RecordId}");
    }

    private static bool IsFinished(ContractStatus status)
    {
        return status is ContractStatus.Finished or ContractStatus.FinishedContractor or ContractStatus.FinishedIssuer;
    }
}
