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

    // The reference is searched by binary search since a year of listings made the pairwise count take seconds.
    [Fact]
    public void The_reference_matches_the_pairwise_count_on_many_rates()
    {
        var random = new Random(7);

        for (var round = 0; round < 200; round++)
        {
            var rates = Enumerable.Range(0, random.Next(0, 40))
                .Select(_ => Math.Round((decimal)random.NextDouble() * 0.12m, 4))
                .ToList();

            Assert.Equal(PairwiseReference(rates), ListingRate.Reference(rates));
        }
    }

    private static decimal? PairwiseReference(List<decimal> rates)
    {
        var plausible = rates.Where(rate => rate > 0m && rate <= 0.1m).ToList();
        var support = Math.Max(Math.Min(3, plausible.Count), (int)Math.Ceiling(plausible.Count * 0.1m));

        return plausible
            .OrderDescending()
            .Cast<decimal?>()
            .FirstOrDefault(rate => plausible.Count(other => other >= rate / 1.2m && other <= rate * 1.2m) >= support);
    }
}
