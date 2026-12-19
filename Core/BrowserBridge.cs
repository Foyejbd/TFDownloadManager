using System.IO.Pipes;
using System.Text.Json;
namespace TFDownloadManager.Core;
public sealed class BrowserBridge : IDisposable
{
    private readonly CancellationTokenSource _stop = new();
    private readonly Action<string, string?> _onDownload;
    private Task? _worker;
    public BrowserBridge(Action<string, string?> onDownload) => _onDownload = onDownload;
    public void Start() => _worker ??= Task.Run(ListenAsync);
    private async Task ListenAsync()
    {
        while (!_stop.IsCancellationRequested)
        {
            try
            {
                await using var server = new NamedPipeServerStream("TFDownloadManager.BrowserBridge", PipeDirection.In, 4, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
                await server.WaitForConnectionAsync(_stop.Token);
                byte[] header = new byte[4];
                if (!await ReadExactAsync(server, header, _stop.Token)) continue;
                int length = BitConverter.ToInt32(header);
                if (length is <= 0 or > 1024 * 1024) continue;
                byte[] payload = new byte[length];
                if (!await ReadExactAsync(server, payload, _stop.Token)) continue;
                using var doc = JsonDocument.Parse(payload);
                var root = doc.RootElement;
                string? url = root.TryGetProperty("url", out var u) ? u.GetString() : null;
                string? name = root.TryGetProperty("filename", out var f) ? f.GetString() : null;
                if (Uri.TryCreate(url, UriKind.Absolute, out var uri) && (uri.Scheme == "http" || uri.Scheme == "https"))
                    _onDownload(uri.ToString(), name);
            }
            catch (OperationCanceledException) when (_stop.IsCancellationRequested) { break; }
            catch { await Task.Delay(300, _stop.Token).ContinueWith(_ => { }); }
        }
    }
    private static async Task<bool> ReadExactAsync(Stream stream, byte[] buffer, CancellationToken token)
    {
        int offset = 0;
        while (offset < buffer.Length) { int n = await stream.ReadAsync(buffer.AsMemory(offset), token); if (n == 0) return false; offset += n; }
        return true;
    }
    public void Dispose() { _stop.Cancel(); try { _worker?.Wait(500); } catch { } _stop.Dispose(); }
}