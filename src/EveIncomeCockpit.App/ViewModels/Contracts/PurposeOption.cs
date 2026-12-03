using EveIncomeCockpit.Core.Contracts;

namespace EveIncomeCockpit.App.ViewModels.Contracts;

/// <summary>
/// A choice for the contract's purpose: automatic (null) or one purpose set by hand.
/// </summary>
public sealed record PurposeOption(string Label, ContractPurpose? Purpose)
{
    public static IReadOnlyList<PurposeOption> All =>
    [
        new(UiText.AutomaticPurpose, null),
        .. Enum.GetValues<ContractPurpose>().Select(purpose => new PurposeOption(UiText.PurposeName(purpose), purpose)),
    ];

    public override string ToString()
    {
        return Label;
    }
}
