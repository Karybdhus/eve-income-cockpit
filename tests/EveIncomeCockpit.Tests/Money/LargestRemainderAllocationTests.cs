using EveIncomeCockpit.Core.Money;

namespace EveIncomeCockpit.Tests.Money;

public sealed class LargestRemainderAllocationTests
{
    [Fact]
    public void Shares_always_sum_to_the_original_amount()
    {
        var shares = LargestRemainderAllocation.Allocate(100.00m, [1m, 1m, 1m]);

        Assert.Equal(100.00m, shares.Sum());
    }

    [Fact]
    public void Leftover_cents_go_to_the_largest_remainders_and_ties_keep_input_order()
    {
        var shares = LargestRemainderAllocation.Allocate(100.00m, [1m, 1m, 1m]);

        Assert.Equal([33.34m, 33.33m, 33.33m], shares);
    }

    [Fact]
    public void Large_amounts_stay_cent_exact()
    {
        var shares = LargestRemainderAllocation.Allocate(2_500_000_000.01m, [3m, 1m]);

        Assert.Equal([1_875_000_000.01m, 625_000_000.00m], shares);
    }

    [Fact]
    public void Zero_weight_receives_nothing()
    {
        var shares = LargestRemainderAllocation.Allocate(10.00m, [0m, 2m]);

        Assert.Equal([0.00m, 10.00m], shares);
    }

    [Theory]
    [InlineData(-1.00)]
    [InlineData(1.001)]
    public void Invalid_amounts_are_rejected(double amount)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => LargestRemainderAllocation.Allocate((decimal)amount, [1m]));
    }
}
