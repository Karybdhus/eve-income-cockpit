namespace EveIncomeCockpit.Core.Loyalty;

/// <summary>The loyalty point balances of one character at one moment, by corporation; a missing corporation has 0.</summary>
public sealed record LoyaltySnapshot(long CharacterId, DateTimeOffset At, IReadOnlyDictionary<long, long> PointsByCorporation)
{
    public long PointsOf(long corporationId)
    {
        return PointsByCorporation.GetValueOrDefault(corporationId);
    }
}
