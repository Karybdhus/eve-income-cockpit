using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Core.Trading;

namespace EveIncomeCockpit.Tests.Trading;

public sealed class CourierCostsTests
{
    private static readonly DateTimeOffset At = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly HashSet<long> Own = [1, 2];

    [Fact]
    public void A_delivered_job_costs_its_reward_and_a_failed_one_returns_the_collateral()
    {
        var events = CourierCosts.Of([View(10, ContractStatus.Finished, acceptor: 900), View(11, ContractStatus.Failed, acceptor: 900)], Own);

        Assert.Equal(new CourierEvent(10, At, 100m, 0m), events[0]);
        Assert.Equal(new CourierEvent(11, At, 0m, 5000m), events[1]);
    }

    [Fact]
    public void Hauling_between_own_characters_or_open_jobs_cost_nothing()
    {
        var events = CourierCosts.Of([View(10, ContractStatus.Finished, acceptor: 2), View(11, ContractStatus.InProgress, acceptor: 900)], Own);

        Assert.Empty(events);
    }

    private static ContractView View(long id, ContractStatus status, long acceptor)
    {
        var contract = new Contract(id, ContractType.Courier, status, 1, 98000001, 0, acceptor, false, null, 100m, 5000m, At.AddDays(-1), At.AddDays(7), At, null, "");

        return new ContractView(contract, null, ContractPurpose.Courier, null);
    }
}
