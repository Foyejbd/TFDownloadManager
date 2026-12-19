namespace TFDownloadManager.Models;
public enum DownloadStatus { Queued, Downloading, Paused, Completed, Failed }
public sealed class DownloadItem
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Url { get; set; } = "";
    public string FileName { get; set; } = "download.bin";
    public string SavePath { get; set; } = "";
    public long TotalBytes { get; set; }
    public long DownloadedBytes { get; set; }
    public double BytesPerSecond { get; set; }
    public DownloadStatus Status { get; set; } = DownloadStatus.Queued;
    public string Error { get; set; } = "";
    public string? ContentTag { get; set; }
    public string? ContentLastModified { get; set; }
    public CancellationTokenSource? Cancellation { get; set; }
    public Task? Worker { get; set; }
    public int Progress => TotalBytes <= 0 ? 0 : (int)Math.Clamp(DownloadedBytes * 100d / TotalBytes, 0, 100);
    public string SizeText => TotalBytes <= 0 ? "Unknown" : FormatBytes(TotalBytes);
    public string DownloadedText => FormatBytes(DownloadedBytes);
    public string SpeedText => BytesPerSecond <= 0 ? "—" : $"{FormatBytes((long)BytesPerSecond)}/s";
    public string Extension => Path.GetExtension(FileName).ToLowerInvariant();
    public string EtaText => BytesPerSecond <= 0 || TotalBytes <= DownloadedBytes ? "—" : TimeSpan.FromSeconds((TotalBytes-DownloadedBytes)/BytesPerSecond).ToString(@"h\:mm\:ss");
    public static string FormatBytes(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        double value = Math.Max(0, bytes); int unit = 0;
        while (value >= 1024 && unit < units.Length - 1) { value /= 1024; unit++; }
        return $"{value:0.##} {units[unit]}";
    }
}