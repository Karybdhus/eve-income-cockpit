using System.IO.Compression;

namespace EveIncomeCockpit.Infrastructure.Industry;

/// <summary>
/// Fetches single tables of a static data release, gzip-compressed as sde.evetech.net sends them, and packs them into
/// one zip in the layout of CCP's full export, so the extractors read both alike.
/// </summary>
internal sealed class SdeTableDownload(HttpClient http)
{
    /// <param name="tables">The tables to fetch, by name and address.</param>
    /// <param name="zipPath">Where the packed tables are written.</param>
    /// <param name="progress">Receives the downloaded share in percent, when the server tells the sizes.</param>
    /// <param name="cancellationToken">Stops the download.</param>
    public async Task SaveAsync(IReadOnlyDictionary<string, Uri> tables, string zipPath, IProgress<int>? progress, CancellationToken cancellationToken)
    {
        var responses = new List<(string Table, HttpResponseMessage Response)>();

        try
        {
            // All headers first, so the progress can count against the total size.
            foreach (var (table, url) in tables)
            {
                responses.Add((table, await OpenAsync(url, cancellationToken).ConfigureAwait(false)));
            }

            var counter = new ProgressCounter(progress, responses.Sum(entry => entry.Response.Content.Headers.ContentLength ?? 0));
            await using var file = File.Create(zipPath);
            using var archive = new ZipArchive(file, ZipArchiveMode.Create);

            foreach (var (table, response) in responses)
            {
                await CopyAsync(response, archive.CreateEntry(table + ".jsonl"), counter, cancellationToken).ConfigureAwait(false);
            }
        }
        finally
        {
            foreach (var (_, response) in responses)
            {
                response.Dispose();
            }
        }
    }

    private async Task<HttpResponseMessage> OpenAsync(Uri url, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.AcceptEncoding.ParseAdd("gzip");
        var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);

        try
        {
            response.EnsureSuccessStatusCode();
        }
        catch (HttpRequestException)
        {
            response.Dispose();
            throw;
        }

        return response;
    }

    private static async Task CopyAsync(HttpResponseMessage response, ZipArchiveEntry entry, ProgressCounter counter, CancellationToken cancellationToken)
    {
        var compressed = response.Content.Headers.ContentEncoding.Contains("gzip", StringComparer.OrdinalIgnoreCase);
        await using var raw = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        await using var counted = new CountingStream(raw, counter);
        await using Stream source = compressed ? new GZipStream(counted, CompressionMode.Decompress) : counted;
        await using var target = entry.Open();

        await source.CopyToAsync(target, cancellationToken).ConfigureAwait(false);
    }

    // Only whole new percents are reported, so the notice is not redrawn for every block.
    private sealed class ProgressCounter(IProgress<int>? progress, long total)
    {
        private long _done;
        private int _reported = -1;

        public void Add(int bytes)
        {
            _done += bytes;

            if (progress is null || total <= 0)
            {
                return;
            }

            var percent = (int)Math.Min(100, _done * 100 / total);

            if (percent != _reported)
            {
                _reported = percent;
                progress.Report(percent);
            }
        }
    }

    // Counts the bytes as they arrive over the wire, before decompression, to match the announced sizes.
    private sealed class CountingStream(Stream inner, ProgressCounter counter) : Stream
    {
        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            var read = inner.Read(buffer, offset, count);
            counter.Add(read);

            return read;
        }

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            var read = await inner.ReadAsync(buffer, cancellationToken).ConfigureAwait(false);
            counter.Add(read);

            return read;
        }

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            return ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();
        }

        public override void Flush()
        {
        }

        public override long Seek(long offset, SeekOrigin origin)
        {
            throw new NotSupportedException();
        }

        public override void SetLength(long value)
        {
            throw new NotSupportedException();
        }

        public override void Write(byte[] buffer, int offset, int count)
        {
            throw new NotSupportedException();
        }
    }
}
