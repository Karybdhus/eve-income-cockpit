using EveIncomeCockpit.Core.Trading;

namespace EveIncomeCockpit.Tests.Trading;

public sealed class ListingRateTests
{
    [Fact]
    public void The_shared_full_rate_is_the_reference_and_single_outliers_are_ignored()
    {
        decimal[] rates = [0.0144m, 0.0145m, 0.0146m, 0.0145m, 0.0038m, 0.0037m, 0.0678m, 0.999m];

        var reference = ListingRate.Reference(rates);

        Assert.Equal(0.0146m, reference);
        Assert.True(ListingRate.IsListing(0.0144m, reference));
        Assert.False(ListingRate.IsListing(0.0038m, reference));
        Assert.False(ListingRate.IsListing(0.0678m, reference));
    }

    [Fact]
    public void One_order_is_its_own_reference_but_never_above_ten_percent()
    {
        Assert.Equal(0.02m, ListingRate.Reference([0.02m]));
        Assert.Null(ListingRate.Reference([0.15m]));
    }

    [Fact]
    public void Two_orders_with_different_rates_give_no_reference()
    {
        var reference = ListingRate.Reference([0.02m, 0.005m]);

        Assert.Null(reference);
        Assert.False(ListingRate.IsListing(0.02m, reference));
    }
}
