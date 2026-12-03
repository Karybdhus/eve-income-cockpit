using EveIncomeCockpit.App.Contracts;
using EveIncomeCockpit.Core.Contracts;

namespace EveIncomeCockpit.App.ViewModels.Contracts;

/// <summary>
/// A choice in one of the contract filters: a label and which rows it keeps.
/// </summary>
public sealed record ContractFilterOption(string Label, Func<ContractListRow, bool> Matches)
{
    public static IReadOnlyList<ContractFilterOption> Purposes =>
    [
        new(UiText.AllPurposes, _ => true),
        .. Enum.GetValues<ContractPurpose>().Select(purpose => new ContractFilterOption(UiText.PurposeName(purpose), row => row.Purpose == purpose)),
    ];

    public static IReadOnlyList<ContractFilterOption> Statuses =>
    [
        new(UiText.AllStatuses, _ => true),
        new(UiText.OpenStatuses, row => row.Status is ContractStatus.Outstanding or ContractStatus.InProgress),
        new(UiText.DoneStatuses, row => row.Status is ContractStatus.Finished or ContractStatus.FinishedIssuer or ContractStatus.FinishedContractor),
        new(UiText.OtherStatuses, row => row.Status is not (ContractStatus.Outstanding or ContractStatus.InProgress
            or ContractStatus.Finished or ContractStatus.FinishedIssuer or ContractStatus.FinishedContractor)),
    ];

    public override string ToString()
    {
        return Label;
    }
}
