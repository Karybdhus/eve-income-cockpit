using System.Net.Http.Headers;

namespace EveIncomeCockpit.Infrastructure.Buyback;

/// <summary>
/// Reads Janice appraisals one after another with the user's own key, only when the user asks for a check. An
/// appraisal already read is never asked again.
/// </summary>
public sealed class JaniceClient(HttpClient http, JaniceKeyStore keys, AppraisalStore appraisals)
{
    public const int CodesPerCheck = 10;
    private const int MaxResponseBytes = 1_000_000;
    private static readonly Uri BaseAddress = new("https://janice.e-351.com/api/rest/v2/appraisal/");

    public bool HasKey => keys.HasKey;

    /// <summary>Reads up to ten unknown codes; returns the codes Janice could not answer.</summary>
    public async Task<IReadOnlySet<string>> ReadAsync(IEnumerable<string> codes, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(codes);

        var key = keys.Read() ?? throw new InvalidOperationException("No Janice key is stored.");
        var known = appraisals.All();
        var failed = new HashSet<string>(StringComparer.Ordinal);

        foreach (var code in codes.Distinct(StringComparer.Ordinal).Where(code => !known.ContainsKey(code)).Take(CodesPerCheck))
        {
            if (!await ReadOneAsync(code, key, cancellationToken).ConfigureAwait(false))
            {
                failed.Add(code);
            }
        }

        return failed;
    }

    private async Task<bool> ReadOneAsync(string code, string key, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(BaseAddress, Uri.EscapeDataString(code)));
        request.Headers.Add("X-ApiKey", key);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        try
        {
            using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);

            if (!response.IsSuccessStatusCode || response.Content.Headers.ContentLength > MaxResponseBytes)
            {
                return false;
            }

            var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            appraisals.Save(JaniceJson.ParseAppraisal(body, code));

            return true;
        }
        catch (Exception error) when (error is HttpRequestException or InvalidDataException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
        {
            return false;
        }
    }
}
