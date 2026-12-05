using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Provenance;

namespace EveIncomeCockpit.Core.Contracts;

/// <summary>
/// What the app knows about item types when it values a contract: the type itself, a unit price and, per sold
/// contract line, the lots it used up (null while the origin picture is not loaded).
/// </summary>
public sealed record ItemFacts(Func<int, ItemType?> TypeOf, Func<int, decimal?> UnitPriceOf, Func<long, ContractItem, DisposalCover?> CoverOf)
{
    public static ItemFacts TypesOnly(Func<int, ItemType?> typeOf)
    {
        return new ItemFacts(typeOf, _ => null, (_, _) => null);
    }
}
