using EveIncomeCockpit.App;
using EveIncomeCockpit.App.Contracts;
using EveIncomeCockpit.App.Income;
using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Core.Wallet;

using static EveIncomeCockpit.Tests.Contracts.ContractSamples;

namespace EveIncomeCockpit.Tests.Income;

public sealed class EntryDetailsTests
{
    private const int KnownSkill = 3405;
    private const int UnknownSkill = 25810;

    private static readonly DateTimeOffset At = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);

    private static readonly ItemType Biology = new(KnownSkill, 270, 16, null, "Biology", "Biologie");

    private readonly EntryDetails _details = new(
        new Dictionary<int, ItemType> { [Mineral.TypeId] = Mineral, [Laser.TypeId] = Laser, [KnownSkill] = Biology },
        new Dictionary<(long, long), (int, long)> { [(1, 77)] = (Mineral.TypeId, 1_000) },
        Ledger());

    [Theory]
    [InlineData("market_transaction", 5_000)]
    [InlineData("market_escrow", -5_000)]
    public void A_sale_and_a_filled_buy_order_name_the_item_of_their_transaction(string refType, int amount)
    {
        var entry = Entry(refType, amount, 77, "market_transaction_id");

        Assert.Equal(UiText.TradedItem(Mineral.Name(UiText.IsGerman), 1_000), _details.Of(entry));
    }

    [Fact]
    public void A_transaction_of_another_character_or_without_context_names_nothing()
    {
        Assert.Null(_details.Of(Entry("market_transaction", 5_000, 77, "market_transaction_id", owner: 2)));
        Assert.Null(_details.Of(Entry("transaction_tax", -50, null, null)));
    }

    [Fact]
    public void A_skill_purchase_names_the_skill_and_falls_back_to_ccps_description()
    {
        Assert.Equal(Biology.Name(UiText.IsGerman), _details.Of(Entry("skill_purchase", -48_750, KnownSkill, "type_id")));
        Assert.Equal("Astrometric Pinpointing", _details.Of(Entry("skill_purchase", -1_300_000, UnknownSkill, "type_id", "Pilot purchased a skill (Astrometric Pinpointing)")));
        Assert.Null(_details.Of(Entry("skill_purchase", -1_300_000, UnknownSkill, "type_id", "no name")));
    }

    [Fact]
    public void A_contract_payment_names_its_offered_items()
    {
        var single = Entry("contract_price", 1_000, 10, "contract_id");
        var several = Entry("contract_price", 1_000, 11, "contract_id");

        Assert.Equal(UiText.TradedItem(Laser.Name(UiText.IsGerman), 2), _details.Of(single));
        Assert.Equal(UiText.FirstOfSeveral(UiText.TradedItem(Mineral.Name(UiText.IsGerman), 500), 1), _details.Of(several));
        Assert.Null(_details.Of(Entry("contract_price", 1_000, 99, "contract_id")));
    }

    private static ContractLedger Ledger()
    {
        var views = new List<ContractView>
        {
            new(ItemExchange(id: 10), [Asked(Mineral.TypeId, 9), Offered(Laser.TypeId, 2, record: 3)], ContractPurpose.Sale, null),
            new(ItemExchange(id: 11), [Offered(Laser.TypeId, 1, record: 2), Offered(Mineral.TypeId, 500, record: 1)], ContractPurpose.Sale, null),
        };

        return new ContractLedger(views, new Dictionary<long, ContractIncome>(), new Dictionary<long, IReadOnlyList<string>>());
    }

    private static JournalEntry Entry(string refType, decimal amount, long? contextId, string? contextType, string description = "synthetic", long owner = 1)
    {
        return new JournalEntry(1, owner, At, refType, amount, null, null, null, contextId, contextType, description, null, null, null);
    }
}
