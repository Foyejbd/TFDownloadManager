using System.IO.Pipes;
using System.Text;
using System.Text.Json;
const string pipeName = "TFDownloadManager.BrowserBridge";
try
{
    using var input = Console.OpenStandardInput();
    using var output = Console.OpenStandardOutput();
    while (true)
    {
        byte[] header = new byte[4];
        if (!await ReadExactAsync(input, header)) break;
        int length = BitConverter.ToInt32(header, 0);
        if (length <= 0 || length > 1024 * 1024) break;
        byte[] payload = new byte[length];
        if (!await ReadExactAsync(input, payload)) break;
        using var doc = JsonDocument.Parse(payload);
        var root = doc.RootElement;
        string? url = root.TryGetProperty("url", out var u) ? u.GetString() : null;
        string? filename = root.TryGetProperty("filename", out var f) ? f.GetString() : null;
        string? referrer = root.TryGetProperty("referrer", out var r) ? r.GetString() : null;
        bool accepted = false;
        if (Uri.TryCreate(url, UriKind.Absolute, out var uri) && (uri.Scheme == "http" || uri.Scheme == "https"))
        {
            try
            {
                using var pipe = new NamedPipeClientStream(".", pipeName, PipeDirection.Out, PipeOptions.Asynchronous);
                await pipe.ConnectAsync(1200);
                var message = JsonSerializer.SerializeToUtf8Bytes(new { type = "download", url = uri.ToString(), filename, referrer, receivedAt = DateTimeOffset.UtcNow });
                byte[] len = BitConverter.GetBytes(message.Length);
                await pipe.WriteAsync(len); await pipe.WriteAsync(message); await pipe.FlushAsync();
                accepted = true;
            }
            catch { }
        }
        byte[] reply = Encoding.UTF8.GetBytes(accepted ? "{\"ok\":true,\"accepted\":true}" : "{\"ok\":false,\"accepted\":false}");
        await output.WriteAsync(BitConverter.GetBytes(reply.Length)); await output.WriteAsync(reply); await output.FlushAsync();
    }
}
catch { Environment.ExitCode = 1; }
static async Task<bool> ReadExactAsync(Stream stream, byte[] buffer)
{
    int offset = 0;
    while (offset < buffer.Length) { int read = await stream.ReadAsync(buffer.AsMemory(offset)); if (read == 0) return false; offset += read; }
    return true;
}