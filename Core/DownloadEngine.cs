using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Win32.SafeHandles;
using TFDownloadManager.Models;
namespace TFDownloadManager.Core;
/// <summary>HTTP downloader with persistent per-segment checkpoints.</summary>
public sealed class DownloadEngine
{
    private static readonly HttpClient Client = new(new SocketsHttpHandler
    {
        AutomaticDecompression = DecompressionMethods.None,
        PooledConnectionLifetime = TimeSpan.FromMinutes(10),
        MaxConnectionsPerServer = 64,
        ConnectTimeout = TimeSpan.FromSeconds(25)
    }) { Timeout = Timeout.InfiniteTimeSpan };
    private sealed class Checkpoint
    {
        public string Url { get; set; } = "";
        public long Length { get; set; }
        public string? ETag { get; set; }
        public string? LastModified { get; set; }
        public int SegmentCount { get; set; }
        public long[] Completed { get; set; } = [];
    }
    public async Task RunAsync(DownloadItem item, int connections, IProgress<DownloadItem> progress, CancellationToken token)
    {
        string part = item.SavePath + ".tfpart", meta = part + ".json";
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(item.SavePath))!);
        item.Status = DownloadStatus.Downloading;
        using var head = new HttpRequestMessage(HttpMethod.Head, item.Url);
        using var hr = await Client.SendAsync(head, HttpCompletionOption.ResponseHeadersRead, token);
        hr.EnsureSuccessStatusCode();
        long length = hr.Content.Headers.ContentLength ?? -1;
        bool ranges = hr.Headers.AcceptRanges.Any(x => x.Equals("bytes", StringComparison.OrdinalIgnoreCase));
        string? etag = hr.Headers.ETag?.ToString();
        string? modified = hr.Content.Headers.LastModified?.ToString("R");
        item.TotalBytes = length; item.ContentTag = etag; item.ContentLastModified = modified;
        if (length <= 0 || !ranges || connections <= 1)
        {
            await SingleStreamAsync(item, part, meta, length, etag, modified, progress, token);
            return;
        }
        int count = Math.Clamp(connections, 1, 32);
        Checkpoint? cp = null;
        if (File.Exists(meta)) { try { cp = JsonSerializer.Deserialize<Checkpoint>(await File.ReadAllTextAsync(meta, token)); } catch { } }
        bool valid = cp != null && cp.Url == item.Url && cp.Length == length && cp.ETag == etag && cp.LastModified == modified && cp.SegmentCount == count && cp.Completed.Length == count && File.Exists(part) && new FileInfo(part).Length == length;
        if (!valid)
        {
            cp = new Checkpoint { Url = item.Url, Length = length, ETag = etag, LastModified = modified, SegmentCount = count, Completed = new long[count] };
            await using var create = new FileStream(part, FileMode.Create, FileAccess.ReadWrite, FileShare.ReadWrite, 4096, FileOptions.Asynchronous | FileOptions.RandomAccess);
            create.SetLength(length); await create.FlushAsync(token);
            await SaveCheckpointAsync(meta, cp, token);
        }
        item.DownloadedBytes = cp!.Completed.Sum(); progress.Report(item);
        await using var file = new FileStream(part, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite, 4096, FileOptions.RandomAccess);
        SafeFileHandle handle = file.SafeFileHandle;
        var gate = new SemaphoreSlim(1, 1);
        var tasks = Enumerable.Range(0, count).Select(async index =>
        {
            long segmentSize = (length + count - 1) / count;
            long start = index * segmentSize, end = Math.Min(length - 1, start + segmentSize - 1);
            if (start > end || cp.Completed[index] >= end - start + 1) return;
            long offset = start + cp.Completed[index];
            using var req = new HttpRequestMessage(HttpMethod.Get, item.Url);
            req.Headers.Range = new RangeHeaderValue(offset, end);
            if (!string.IsNullOrEmpty(etag) && EntityTagHeaderValue.TryParse(etag, out var tag)) req.Headers.IfRange = new RangeConditionHeaderValue(tag);
            else if (DateTimeOffset.TryParse(modified, out var date)) req.Headers.IfRange = new RangeConditionHeaderValue(date);
            using var res = await Client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, token);
            if (res.StatusCode != HttpStatusCode.PartialContent || res.Content.Headers.ContentRange?.From != offset)
                throw new HttpRequestException("The server changed the file or did not honor the requested byte range. Checkpoint preserved.");
            await using var input = await res.Content.ReadAsStreamAsync(token);
            byte[] buffer = new byte[128 * 1024]; long written = cp.Completed[index]; var sw = Stopwatch.StartNew(); long last = written;
            while (true)
            {
                int read = await input.ReadAsync(buffer, token); if (read == 0) break;
                await RandomAccess.WriteAsync(handle, buffer.AsMemory(0, read), offset, token);
                offset += read; written += read;
                await gate.WaitAsync(token);
                try
                {
                    cp.Completed[index] = written; item.DownloadedBytes = cp.Completed.Sum();
                    if (sw.ElapsedMilliseconds >= 700) { item.BytesPerSecond = (written - last) * 1000d / sw.ElapsedMilliseconds; last = written; sw.Restart(); await SaveCheckpointAsync(meta, cp, token); progress.Report(item); }
                }
                finally { gate.Release(); }
            }
            await gate.WaitAsync(token);
            try { await SaveCheckpointAsync(meta, cp, token); progress.Report(item); }
            finally { gate.Release(); }
            if (written != end - start + 1) throw new EndOfStreamException("A segment ended before all expected bytes arrived. Resume to continue.");
        });
        await Task.WhenAll(tasks);
        if (cp.Completed.Sum() != length) throw new IOException("Not all segments completed. Resume to continue.");
        await file.FlushAsync(token); file.Flush(true);
        File.Move(part, item.SavePath, true); if (File.Exists(meta)) File.Delete(meta);
        item.DownloadedBytes = length; item.BytesPerSecond = 0; item.Status = DownloadStatus.Completed; progress.Report(item);
    }
    private static async Task SaveCheckpointAsync(string path, Checkpoint cp, CancellationToken token)
    {
        string temp = path + ".tmp"; await File.WriteAllTextAsync(temp, JsonSerializer.Serialize(cp), token); File.Move(temp, path, true);
    }
    private static async Task SingleStreamAsync(DownloadItem item, string part, string meta, long length, string? etag, string? modified, IProgress<DownloadItem> progress, CancellationToken token)
    {
        long offset = File.Exists(part) ? new FileInfo(part).Length : 0;
        using var req = new HttpRequestMessage(HttpMethod.Get, item.Url);
        if (offset > 0) { req.Headers.Range = new RangeHeaderValue(offset, null); if (!string.IsNullOrEmpty(etag) && EntityTagHeaderValue.TryParse(etag, out var tag)) req.Headers.IfRange = new RangeConditionHeaderValue(tag); }
        using var res = await Client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, token);
        if (offset > 0 && res.StatusCode != HttpStatusCode.PartialContent) offset = 0;
        res.EnsureSuccessStatusCode();
        item.TotalBytes = res.Content.Headers.ContentRange?.Length ?? (res.Content.Headers.ContentLength is long n ? n + offset : length);
        await using var input = await res.Content.ReadAsStreamAsync(token);
        await using var output = new FileStream(part, offset > 0 ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.Read, 128 * 1024, true);
        byte[] buffer = new byte[128 * 1024]; var sw = Stopwatch.StartNew(); long last = offset;
        while (true) { int read = await input.ReadAsync(buffer, token); if (read == 0) break; await output.WriteAsync(buffer.AsMemory(0, read), token); item.DownloadedBytes += read; if (sw.ElapsedMilliseconds >= 500) { item.BytesPerSecond = (item.DownloadedBytes - last) * 1000d / sw.ElapsedMilliseconds; last = item.DownloadedBytes; sw.Restart(); progress.Report(item); } }
        await output.FlushAsync(token); output.Flush(true);
        File.Move(part, item.SavePath, true); if (File.Exists(meta)) File.Delete(meta);
        item.Status = DownloadStatus.Completed; item.BytesPerSecond = 0; progress.Report(item);
    }
}