namespace EveIncomeCockpit.Core.Assets;

/// <summary>
/// The wealth of one character at one moment. Secured wealth is wallet, valued assets and buy-order escrow;
/// it is unknown as soon as one of them was not measured, never a too-low number. Pending sell-order value
/// is reported apart from it. A change in wealth is valuation, never income.
/// </summary>
public sealed record WealthSnapshot(
    string CharacterId,
    DateTimeOffset ObservedAt,
    decimal? Wallet,
    AssetValue? Assets,
    decimal? BuyEscrow,
    decimal? SellPending)
{
    public decimal? Secured => Wallet is { } wallet && Assets is { } assets && BuyEscrow is { } escrow
        ? wallet + assets.Total + escrow
        : null;

    public IReadOnlyList<WealthPart> MissingParts
    {
        get
        {
            var missing = new List<WealthPart>();
            AddIfMissing(missing, WealthPart.Wallet, Wallet is null);
            AddIfMissing(missing, WealthPart.Assets, Assets is null);
            AddIfMissing(missing, WealthPart.BuyOrders, BuyEscrow is null);
            AddIfMissing(missing, WealthPart.SellOrders, SellPending is null);

            return missing;
        }
    }

    /// <summary>The measured slices of secured wealth; unmeasured parts are absent, not 0.</summary>
    public IReadOnlyDictionary<WealthCategory, decimal> Slices()
    {
        var slices = new Dictionary<WealthCategory, decimal>();

        if (Wallet is { } wallet)
        {
            slices[WealthCategory.Wallet] = wallet;
        }

        if (BuyEscrow is { } escrow)
        {
            slices[WealthCategory.BuyOrderEscrow] = escrow;
        }

        foreach (var (category, value) in Assets?.ByCategory ?? new Dictionary<WealthCategory, decimal>())
        {
            slices[category] = value;
        }

        return slices;
    }

    private static void AddIfMissing(List<WealthPart> missing, WealthPart part, bool isMissing)
    {
        if (isMissing)
        {
            missing.Add(part);
        }
    }
}
