using EveIncomeCockpit.Infrastructure.Diagnostics;

namespace EveIncomeCockpit.Tests.Storage;

public sealed class ErrorLogTests : IDisposable
{
    private readonly TemporaryDatabase _folder = new();
    private readonly MovingClock _clock = new();
    private readonly ErrorLog _log;

    public ErrorLogTests()
    {
        _log = new ErrorLog(Path.Combine(_folder.Folder, "logs"), _clock);
    }

    [Fact]
    public void An_error_is_written_to_the_file_of_its_day()
    {
        _log.Write("page load", new InvalidOperationException("Ledger broken"));

        var text = File.ReadAllText(_log.FileFor(_clock.GetUtcNow()));

        Assert.Contains("page load", text, StringComparison.Ordinal);
        Assert.Contains("Ledger broken", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Authorization: Bearer abc.def-123", "Authorization: Bearer [token]")]
    [InlineData("GET /callback?code=Xy12Zz&state=1", "GET /callback?code=[hidden]&state=1")]
    [InlineData("refresh_token=aGVsbG8 failed", "refresh_token=[hidden] failed")]
    [InlineData("jwt eyJhbGciOi.eyJzdWIi.c2lnbmF0dXJl end", "jwt [token] end")]
    public void Tokens_and_codes_never_reach_the_log(string details, string expected)
    {
        Assert.Equal(expected, ErrorLog.Mask(details));
    }

    [Fact]
    public void Only_the_newest_days_are_kept()
    {
        for (var day = 0; day < ErrorLog.KeptFiles + 3; day++)
        {
            _log.Write("test", "entry");
            _clock.Advance(TimeSpan.FromDays(1));
        }

        Assert.Equal(ErrorLog.KeptFiles, Directory.GetFiles(_log.Folder, "errors-*.log").Length);
    }

    public void Dispose()
    {
        _folder.Dispose();
    }

    private sealed class MovingClock : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

        public void Advance(TimeSpan step)
        {
            _now += step;
        }

        public override DateTimeOffset GetUtcNow()
        {
            return _now;
        }
    }
}
