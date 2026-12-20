using System.Net;
using System.Net.Http.Headers;

namespace EveIncomeCockpit.Infrastructure.Buyback;

/// <summary>
/// Reads Janice appraisals one after another with the user's own key, at a sync or when the user asks for a check. An
/// appraisal already read is never asked again. A short pause between requests keeps a long list from arriving as a
/// burst, and a refused key or a rate limit ends the run instead of failing every remaining code.
/// </summary>
public sealed class JaniceClient(HttpClient http, JaniceKeyStore keys, AppraisalStore appraisals, TimeProvider clock)
{
    private const int MaxResponseBytes = 1_000_000;
    private static readonly TimeSpan PauseBetweenRequests = TimeSpan.FromMilliseconds(500);
    private static readonly Uri BaseAddress = new("https://janice.e-351.com/api/rest/v2/appraisal/");

    private enum ReadResult
    {
        Read,
        Failed,
        Stop,
    }

    public bool HasKey => keys.HasKey;

    /// <summary>Reads every unknown code; returns the codes Janice could not answer.</summary>
    public async Task<IReadOnlySet<string>> ReadAsync(IEnumerable<string> codes, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(codes);

        var key = keys.Read() ?? throw new InvalidOperationException("No Janice key is stored.");
        var known = appraisals.All();
        var failed = new HashSet<string>(StringComparer.Ordinal);
        var first = true;

        foreach (var code in codes.Distinct(StringComparer.Ordinal).Where(code => !known.ContainsKey(code)))
        {
            if (!first)
            {
                await Task.Delay(PauseBetweenRequests, clock, cancellationToken).ConfigureAwait(false);
            }

            first = false;
            var result = await ReadOneAsync(code, key, cancellationToken).ConfigureAwait(false);

            if (result == ReadResult.Stop)
            {
                failed.Add(code);
                break;
            }

            if (result == ReadResult.Failed)
            {
                failed.Add(code);
            }
        }

        return failed;
    }

    private async Task<ReadResult> ReadOneAsync(string code, string key, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(BaseAddress, Uri.EscapeDataString(code)));
        request.Headers.Add("X-ApiKey", key);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        try
        {
            using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);

            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests)
            {
                return ReadResult.Stop;
            }

            if (!response.IsSuccessStatusCode || response.Content.Headers.ContentLength > MaxResponseBytes)
            {
                return ReadResult.Failed;
            }

            var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            appraisals.Save(JaniceJson.ParseAppraisal(body, code));

            return ReadResult.Read;
        }
        catch (Exception error) when (error is HttpRequestException or InvalidDataException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
        {
            return ReadResult.Failed;
        }
    }
}
