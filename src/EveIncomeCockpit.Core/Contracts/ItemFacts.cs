using EveIncomeCockpit.Core.Assets;

namespace EveIncomeCockpit.Core.Contracts;

/// <summary>
/// What the app knows about item types when it values a contract: the type itself, a unit price and when
/// an own character first bought it, on the market or through a contract (null if never).
/// </summary>
public sealed record ItemFacts(Func<int, ItemType?> TypeOf, Func<int, decimal?> UnitPriceOf, Func<int, DateTimeOffset?> FirstPurchaseOf)
{
    public static ItemFacts TypesOnly(Func<int, ItemType?> typeOf)
    {
        return new ItemFacts(typeOf, _ => null, _ => null);
    }
}
