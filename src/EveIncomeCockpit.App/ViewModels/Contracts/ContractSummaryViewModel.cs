using EveIncomeCockpit.App.Contracts;
using EveIncomeCockpit.Core.Contracts;

namespace EveIncomeCockpit.App.ViewModels.Contracts;

/// <summary>
/// What a contract is: heading, title with its Janice link, dates and amounts, the percent of a read Janice appraisal
/// and the items with today's value. Shared by the contract page and the buyback check.
/// </summary>
public sealed class ContractSummaryViewModel
{
    public ContractSummaryViewModel(string heading, Contract contract, IReadOnlyList<ContractDetailItem> items, decimal? appraisalShare)
    {
        ArgumentNullException.ThrowIfNull(contract);
        ArgumentNullException.ThrowIfNull(items);

        Heading = heading;
        Title = contract.Title;
        JaniceUrl = JaniceLink.Find(contract.Title);
        Facts = Fact.Of(contract, appraisalShare);
        Items = items.Select(item => new ItemLine(item)).ToList();
    }

    public string Heading { get; }

    public string Title { get; }

    public bool HasTitle => Title.Length > 0;

    /// <summary>The Janice appraisal named in the title, to check the price with one click.</summary>
    public Uri? JaniceUrl { get; }

    public bool HasJanice => JaniceUrl is not null;

    public IReadOnlyList<Fact> Facts { get; }

    public IReadOnlyList<ItemLine> Items { get; }

    public bool HasItems => Items.Count > 0;

    /// <summary>A labelled fact such as a date or an amount.</summary>
    public sealed record Fact(string Label, string Value)
    {
        public static IReadOnlyList<Fact> Of(Contract contract, decimal? appraisalShare)
        {
            ArgumentNullException.ThrowIfNull(contract);

            var facts = new List<Fact> { new(UiText.DetailIssued, UiText.DateTime(contract.DateIssued)) };

            facts.Add(contract.DateCompleted is { } completed ? new(UiText.DetailCompleted, UiText.DateTime(completed)) : new(UiText.DetailExpires, UiText.DateTime(contract.DateExpired)));
            AddAmount(facts, UiText.DetailPrice, contract.Price);
            AddAmount(facts, UiText.DetailReward, contract.Reward);
            AddAmount(facts, UiText.DetailCollateral, contract.Collateral);

            if (appraisalShare is { } share)
            {
                facts.Add(new(UiText.DetailAppraisalShare, UiText.PercentNumber(share) + " %"));
            }

            return facts;
        }

        private static void AddAmount(List<Fact> facts, string label, decimal? amount)
        {
            if (amount is > 0m)
            {
                facts.Add(new(label, UiText.Isk(amount.Value)));
            }
        }
    }

    /// <summary>One item line: quantity and name, marked when it is asked for rather than offered.</summary>
    public sealed class ItemLine(ContractDetailItem item)
    {
        public string Name { get; } = $"{UiText.Quantity(item.Quantity)}× {item.Name}{(item.IsIncluded ? "" : $" ({UiText.DetailRequested})")}";

        public string Value { get; } = item.Value is { } value ? UiText.ShortIsk(value) : UiText.NoPrice;
    }
}
