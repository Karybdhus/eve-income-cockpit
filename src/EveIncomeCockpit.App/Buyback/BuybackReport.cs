using System.Globalization;

using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Buyback;
using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Buyback;
using EveIncomeCockpit.Infrastructure.Characters;
using EveIncomeCockpit.Infrastructure.Contracts;
using EveIncomeCockpit.Infrastructure.Corporation;

namespace EveIncomeCockpit.App.Buyback;

/// <summary>
/// Loads the buyback check. A connected character with a finance role shows every item exchange members sent to its
/// corporation; otherwise only the user's own characters' item exchanges to their corporation appear. Appraisals are
/// read from Janice only when the user asks.
/// </summary>
public sealed class BuybackReport(
    BuybackStores buyback, ContractStore contracts, CharacterStore characters, CorporationStore corporation, AssetModuleStores stores, JaniceClient janice, TimeProvider clock)
{
    private static readonly TimeSpan UrgentBefore = TimeSpan.FromHours(48);
    private readonly HashSet<string> _failedCodes = new(StringComparer.Ordinal);

    public BuybackRuleText RuleText => new(buyback.Rules, stores.Types);

    public BuybackReportResult Load(long? corporationId, bool openOnly)
    {
        var own = characters.List().ToDictionary(character => long.Parse(character.CharacterId, CultureInfo.InvariantCulture), character => character.Name);
        var candidates = Candidates(own.Keys.ToHashSet(), SeesAll(own));
        var corporations = Corporations(candidates, SeesAll(own));
        var selected = corporations.FirstOrDefault(choice => choice.CorporationId == corporationId) ?? corporations.FirstOrDefault();

        if (selected is null)
        {
            return new BuybackReportResult(corporations, null, BuybackRules.Default, [], janice.HasKey);
        }

        var rules = buyback.Rules.For(selected.CorporationId);
        var lookup = new RowLookup(rules, own, buyback.Appraisals.All(), buyback.Names.All(), stores.Locations.All(), stores.Types.All());
        var rows = candidates.Where(candidate => candidate.CorporationId == selected.CorporationId && (!openOnly || candidate.Contract.IsOpen))
            .Select(candidate => RowOf(candidate, lookup))
            .OrderBy(row => row.Expires)
            .ToList();

        return new BuybackReportResult(corporations, selected, rules, rows, janice.HasKey);
    }

    /// <summary>Reads the appraisals of up to ten open contracts of the corporation; returns how many could not be read.</summary>
    public async Task<int> CheckAsync(long corporationId, CancellationToken cancellationToken)
    {
        var codes = Load(corporationId, openOnly: true).Rows
            .Where(row => row.Link.Code is not null && row.Quote is null)
            .Select(row => row.Link.Code!)
            .Distinct(StringComparer.Ordinal)
            .Take(JaniceClient.CodesPerCheck)
            .ToList();
        var failed = await janice.ReadAsync(codes, cancellationToken).ConfigureAwait(false);

        _failedCodes.ExceptWith(codes);
        _failedCodes.UnionWith(failed);

        return failed.Count;
    }

    // Access counts only from connected characters, like the corporation page.
    private Dictionary<long, string> SeesAll(Dictionary<long, string> own)
    {
        var connected = characters.List().Where(character => character.IsConnected)
            .Select(character => long.Parse(character.CharacterId, CultureInfo.InvariantCulture)).ToHashSet();

        return corporation.Accesses()
            .Where(access => access.OpensFinances && connected.Contains(access.CharacterId) && own.ContainsKey(access.CharacterId))
            .GroupBy(access => access.CorporationId)
            .ToDictionary(group => group.Key, group => group.First().CorporationName);
    }

    private List<CorporationContract> Candidates(HashSet<long> own, Dictionary<long, string> seesAll)
    {
        var byId = buyback.Contracts.All().Where(entry => seesAll.ContainsKey(entry.CorporationId)).ToDictionary(entry => entry.Contract.ContractId);

        foreach (var (contract, items) in contracts.All())
        {
            var toOwnCorporation = contract.Type == ContractType.ItemExchange && own.Contains(contract.IssuerId)
                && contract.AssigneeId == contract.IssuerCorporationId && !contract.ForCorporation;

            if (toOwnCorporation)
            {
                byId.TryAdd(contract.ContractId, new CorporationContract(contract.IssuerCorporationId, contract, items));
            }
        }

        return [.. byId.Values];
    }

    private List<BuybackCorporation> Corporations(List<CorporationContract> candidates, Dictionary<long, string> seesAll)
    {
        var names = corporation.Accesses().GroupBy(access => access.CorporationId).ToDictionary(group => group.Key, group => group.First().CorporationName);

        return candidates.Select(candidate => candidate.CorporationId).Concat(seesAll.Keys).Distinct()
            .Select(id => new BuybackCorporation(id, names.GetValueOrDefault(id, id.ToString(CultureInfo.InvariantCulture)), seesAll.ContainsKey(id)))
            .OrderBy(choice => choice.Name, StringComparer.CurrentCulture)
            .ToList();
    }

    private BuybackRow RowOf(CorporationContract candidate, RowLookup lookup)
    {
        var contract = candidate.Contract;
        var link = AppraisalLink.Find(contract.Title);
        var quote = link.Code is { } code ? lookup.Quotes.GetValueOrDefault(code) : null;
        var check = new BuybackContract(contract.Price, link, ItemGroups(candidate.Items, lookup.Types))
        {
            RequestsItems = candidate.Items?.Any(item => !item.IsIncluded) == true,
        };
        var verdict = BuybackCheck.Evaluate(check, quote, lookup.Rules, janice.HasKey, link.Code is { } read && _failedCodes.Contains(read), clock.GetUtcNow());
        var urgent = contract.IsOpen && contract.DateExpired - clock.GetUtcNow() < UrgentBefore;

        return new BuybackRow(contract.ContractId, candidate.CorporationId, lookup.IssuerName(contract.IssuerId), lookup.LocationName(contract.StartLocationId),
            contract.DateExpired, urgent, contract.IsOpen, contract.Price, link, quote, verdict);
    }

    private static List<int>? ItemGroups(IReadOnlyList<ContractItem>? items, IReadOnlyDictionary<int, ItemType> types)
    {
        if (items is null || items.Any(item => !types.ContainsKey(item.TypeId)))
        {
            return null;
        }

        return items.Where(item => item.IsIncluded).Select(item => types[item.TypeId].GroupId).Distinct().ToList();
    }

    // Read once per load, so a long list does not ask the database for every row.
    private sealed record RowLookup(
        BuybackRules Rules, Dictionary<long, string> Own, IReadOnlyDictionary<string, AppraisalQuote> Quotes, IReadOnlyDictionary<long, string> Names,
        IReadOnlyDictionary<long, string> Places, IReadOnlyDictionary<int, ItemType> Types)
    {
        public string IssuerName(long issuerId)
        {
            return Own.TryGetValue(issuerId, out var name) || Names.TryGetValue(issuerId, out name) ? name : issuerId.ToString(CultureInfo.InvariantCulture);
        }

        public string LocationName(long? locationId)
        {
            if (locationId is not { } id)
            {
                return UiText.Unknown;
            }

            return Places.TryGetValue(id, out var name) ? name : id.ToString(CultureInfo.InvariantCulture);
        }
    }
}
