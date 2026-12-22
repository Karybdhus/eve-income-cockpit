using System.Net.Http.Headers;

using EveIncomeCockpit.Infrastructure.Sync;
using EveIncomeCockpit.Infrastructure.Wallet;
using EveIncomeCockpit.Tests.Esi;

namespace EveIncomeCockpit.Tests.Wallet;

public sealed class WalletSourceTests : IDisposable
{
    private readonly EsiFixture _esi = new();
    private readonly WalletStore _store;
    private readonly SyncSourceContext _context;

    public WalletSourceTests()
    {
        _store = new WalletStore(_esi.DatabasePath);
        _context = new SyncSourceContext("90000001", _esi.Client, _esi.Pages);
    }

    private static DateTimeOffset Day => new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task The_balance_is_stored_exactly()
    {
        _esi.Server.Reply(() => EsiFixture.Json("1234567890.12"));

        await new WalletBalanceSource(_store).RunAsync(_context, TestContext.Current.CancellationToken);

        Assert.Equal(1_234_567_890.12m, _store.LatestBalance("90000001"));
    }

    [Fact]
    public async Task Journal_pages_are_merged_by_id_and_a_resync_adds_no_duplicates()
    {
        ReplyJournal(pages: 2, """[{"id":2,"date":"2026-12-01T10:00:00Z","ref_type":"bounty_prizes","amount":1000.5,"description":"b"}]""");
        ReplyJournal(pages: 2, """[{"id":1,"date":"2026-12-01T09:00:00Z","ref_type":"brokers_fee","amount":-5,"description":"f"}]""");
        _esi.Clock.Advance(TimeSpan.FromHours(1));
        ReplyJournal(pages: 1, """[{"id":2,"date":"2026-12-01T10:00:00Z","ref_type":"bounty_prizes","amount":1000.5,"description":"b"}]""");

        var source = new WalletJournalSource(_store);
        await source.RunAsync(_context, TestContext.Current.CancellationToken);
        await source.RunAsync(_context, TestContext.Current.CancellationToken);

        var stored = _store.Journal(Day, Day.AddDays(1));
        Assert.Equal([2L, 1L], stored.Select(entry => entry.Id));
        Assert.Equal(1000.5m, stored[0].Amount);
    }

    [Fact]
    public async Task Contradicting_duplicates_across_pages_reject_the_batch()
    {
        ReplyJournal(pages: 2, """[{"id":7,"date":"2026-12-01T10:00:00Z","ref_type":"bounty_prizes","amount":10,"description":"x"}]""");
        ReplyJournal(pages: 2, """[{"id":7,"date":"2026-12-01T10:00:00Z","ref_type":"bounty_prizes","amount":99,"description":"x"}]""");

        await Assert.ThrowsAsync<SyncImportException>(
            () => new WalletJournalSource(_store).RunAsync(_context, TestContext.Current.CancellationToken));

        Assert.Empty(_store.Journal(Day, Day.AddDays(1)));
    }

    [Fact]
    public async Task A_rejected_batch_is_not_reported_as_read_while_its_pages_come_from_the_cache()
    {
        ReplyJournal(pages: 2, """[{"id":7,"date":"2026-12-01T10:00:00Z","ref_type":"bounty_prizes","amount":10,"description":"x"}]""");
        ReplyJournal(pages: 2, """[{"id":7,"date":"2026-12-01T10:00:00Z","ref_type":"bounty_prizes","amount":99,"description":"x"}]""");
        var source = new WalletJournalSource(_store);

        await Assert.ThrowsAsync<SyncImportException>(() => source.RunAsync(_context, TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<SyncImportException>(() => source.RunAsync(_context, TestContext.Current.CancellationToken));

        Assert.Equal(2, _esi.Server.Requests.Count);
    }

    [Fact]
    public async Task Malformed_journal_data_is_rejected_as_a_whole()
    {
        ReplyJournal(pages: 1, """{"error":"not a list"}""");

        await Assert.ThrowsAsync<SyncImportException>(
            () => new WalletJournalSource(_store).RunAsync(_context, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Transactions_follow_the_cursor_until_only_the_echo_comes_back()
    {
        _esi.Server.Reply(() => EsiFixture.Json(Transactions(30, 20)));
        _esi.Server.Reply(() => EsiFixture.Json(Transactions(20, 10)));
        _esi.Server.Reply(() => EsiFixture.Json(Transactions(10)));

        var result = await new WalletTransactionSource(_store).RunAsync(_context, TestContext.Current.CancellationToken);

        Assert.True(result.IsComplete);
        Assert.Equal(3, _esi.Server.Requests.Count);
        Assert.EndsWith("from_id=20", _esi.Server.Requests[1].RequestUri!.Query, StringComparison.Ordinal);
        Assert.Equal(30, _store.NewestTransactionId("90000001"));
    }

    [Fact]
    public async Task A_cursor_page_with_newer_ids_is_an_error()
    {
        _esi.Server.Reply(() => EsiFixture.Json(Transactions(30, 20)));
        _esi.Server.Reply(() => EsiFixture.Json(Transactions(25)));

        await Assert.ThrowsAsync<SyncImportException>(
            () => new WalletTransactionSource(_store).RunAsync(_context, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_walk_that_fails_on_a_later_page_saves_nothing_so_the_next_walk_reads_the_older_rows_too()
    {
        _esi.Server.Reply(() => EsiFixture.Json(Transactions(30, 20)));
        _esi.Server.Reply(() => EsiFixture.Json(Transactions(25)));
        var source = new WalletTransactionSource(_store);

        await Assert.ThrowsAsync<SyncImportException>(() => source.RunAsync(_context, TestContext.Current.CancellationToken));

        Assert.Null(_store.NewestTransactionId("90000001"));

        _esi.Clock.Advance(TimeSpan.FromHours(1));
        _esi.Server.Reply(() => EsiFixture.Json(Transactions(30, 20)));
        _esi.Server.Reply(() => EsiFixture.Json(Transactions(20, 10)));
        _esi.Server.Reply(() => EsiFixture.Json(Transactions(10)));

        var result = await source.RunAsync(_context, TestContext.Current.CancellationToken);

        Assert.True(result.IsComplete);
        Assert.Equal([10L, 20L, 30L], _store.TradedItems(Day, Day.AddDays(1)).Keys.Select(key => key.TransactionId).Order());
    }

    public void Dispose()
    {
        _esi.Dispose();
    }

    private void ReplyJournal(int pages, string body)
    {
        _esi.Server.Reply(() =>
        {
            var response = EsiFixture.Json(body);
            response.Headers.Add("X-Pages", pages.ToString(System.Globalization.CultureInfo.InvariantCulture));
            response.Headers.CacheControl = new CacheControlHeaderValue { MaxAge = TimeSpan.FromMinutes(30) };

            return response;
        });
    }

    private static string Transactions(params long[] ids)
    {
        var rows = ids.Select(id =>
            $$"""{"transaction_id":{{id}},"date":"2026-12-01T10:00:00Z","type_id":34,"quantity":100,"unit_price":5.25,"client_id":99,"location_id":60003760,"is_buy":false,"is_personal":true,"journal_ref_id":{{id + 1000}}}""");

        return "[" + string.Join(",", rows) + "]";
    }
}
