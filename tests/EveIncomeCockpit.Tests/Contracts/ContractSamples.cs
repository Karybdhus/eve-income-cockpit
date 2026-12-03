using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Contracts;

namespace EveIncomeCockpit.Tests.Contracts;

/// <summary>
/// Synthetic contracts. Characters 1 and 2 are the user's own, 500 is their corporation, 900 a stranger.
/// </summary>
internal static class ContractSamples
{
    public const long Corporation = 500;
    public const long Stranger = 900;

    public static readonly DateTimeOffset Issued = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    public static readonly ItemType Veldspar = new(1230, 462, EveIds.CategoryAsteroid, null, "Veldspar", "Veldspar");
    public static readonly ItemType Laser = new(3001, 53, EveIds.CategoryModule, null, "Laser", "Laser");
    public static readonly ItemType Mineral = new(34, 18, EveIds.CategoryMaterial, null, "Tritanium", "Tritanium");

    public static Contract ItemExchange(
        long id = 10,
        long issuer = 1,
        long assignee = Corporation,
        long acceptor = 0,
        decimal price = 1_000m,
        ContractStatus status = ContractStatus.Outstanding,
        DateTimeOffset? expires = null)
    {
        return new Contract(id, ContractType.ItemExchange, status, issuer, Corporation, assignee, acceptor, ForCorporation: false,
            price, 0m, 0m, Issued, expires ?? Issued.AddDays(14), null, 60003760, "");
    }

    public static Contract Courier(long id = 20, long issuer = Stranger, long acceptor = 1, ContractStatus status = ContractStatus.Finished)
    {
        return new Contract(id, ContractType.Courier, status, issuer, 600, 0, acceptor, ForCorporation: false,
            0m, 5_000_000m, 100_000_000m, Issued, Issued.AddDays(7), Issued.AddDays(1), 60003760, "");
    }

    public static ContractItem Offered(int typeId, long quantity, long record = 1)
    {
        return new ContractItem(record, typeId, quantity, IsIncluded: true);
    }

    public static ContractItem Asked(int typeId, long quantity, long record = 2)
    {
        return new ContractItem(record, typeId, quantity, IsIncluded: false);
    }

    public static ItemType? TypeOf(int typeId)
    {
        return new[] { Veldspar, Laser, Mineral }.FirstOrDefault(type => type.TypeId == typeId);
    }
}
