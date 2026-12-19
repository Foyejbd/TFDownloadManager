using System.Diagnostics;
using System.Net;

namespace TFDownloadManager;

public sealed class MainForm : Form
{
    private readonly DataGridView _grid = new();
    private readonly TextBox _urlBox = new();
    private readonly Button _addButton = new();
    private readonly Button _startButton = new();
    private readonly Button _cancelButton = new();
    private readonly Label _status = new();
    private readonly HttpClient _http = new();
    private readonly Dictionary<int, CancellationTokenSource> _active = new();
    private int _nextId = 1;

    public MainForm()
    {
        Text = "TF Download Manager";
        MinimumSize = new Size(900, 560);
        Size = new Size(1120, 700);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(15, 17, 28);
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 9F);

        var header = new Label
        {
            Text = "TF DOWNLOAD MANAGER",
            Dock = DockStyle.Top,
            Height = 64,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(22, 0, 0, 0),
            Font = new Font("Segoe UI Semibold", 17F, FontStyle.Bold),
            ForeColor = Color.FromArgb(105, 220, 255),
            BackColor = Color.FromArgb(20, 23, 38)
        };
        Controls.Add(header);

        var top = new Panel { Dock = DockStyle.Top, Height = 74, Padding = new Padding(16), BackColor = Color.FromArgb(22, 25, 41) };
        _urlBox.PlaceholderText = "Paste a direct download URL...";
        _urlBox.Dock = DockStyle.Fill;
        StyleTextBox(_urlBox);
        _addButton.Text = "Add URL";
        StyleButton(_addButton, Color.FromArgb(104, 78, 220));
        _addButton.Width = 110;
        _addButton.Dock = DockStyle.Right;
        _addButton.Click += (_, _) => AddDownload();
        top.Controls.Add(_urlBox);
        top.Controls.Add(_addButton);
        Controls.Add(top);

        _grid.Dock = DockStyle.Fill;
        _grid.BackgroundColor = Color.FromArgb(17, 19, 31);
        _grid.BorderStyle = BorderStyle.None;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.ReadOnly = true;
        _grid.RowHeadersVisible = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.EnableHeadersVisualStyles = false;
        _grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(31, 35, 56);
        _grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        _grid.DefaultCellStyle.BackColor = Color.FromArgb(21, 24, 39);
        _grid.DefaultCellStyle.ForeColor = Color.Gainsboro;
        _grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(61, 57, 100);
        _grid.DefaultCellStyle.SelectionForeColor = Color.White;
        _grid.RowTemplate.Height = 34;
        _grid.Columns.Add("File", "File");
        _grid.Columns.Add("Size", "Size");
        _grid.Columns.Add("Progress", "Progress");
        _grid.Columns.Add("Speed", "Speed");
        _grid.Columns.Add("State", "Status");
        Controls.Add(_grid);

        var footer = new Panel { Dock = DockStyle.Bottom, Height = 64, Padding = new Padding(16), BackColor = Color.FromArgb(20, 23, 38) };
        _status.Text = "Ready";
        _status.Dock = DockStyle.Left;
        _status.Width = 400;
        _status.TextAlign = ContentAlignment.MiddleLeft;
        _cancelButton.Text = "Cancel";
        StyleButton(_cancelButton, Color.FromArgb(170, 55, 83));
        _cancelButton.Dock = DockStyle.Right;
        _cancelButton.Width = 100;
        _cancelButton.Click += (_, _) => CancelSelected();
        _startButton.Text = "Start";
        StyleButton(_startButton, Color.FromArgb(20, 150, 130));
        _startButton.Dock = DockStyle.Right;
        _startButton.Width = 100;
        _startButton.Click += async (_, _) => await StartSelectedAsync();
        footer.Controls.Add(_status);
        footer.Controls.Add(_cancelButton);
        footer.Controls.Add(_startButton);
        Controls.Add(footer);

        _http.Timeout = Timeout.InfiniteTimeSpan;
    }

    private static void StyleTextBox(TextBox box)
    {
        box.BackColor = Color.FromArgb(31, 35, 55);
        box.ForeColor = Color.White;
        box.BorderStyle = BorderStyle.FixedSingle;
        box.Font = new Font("Segoe UI", 10F);
    }

    private static void StyleButton(Button button, Color color)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0;
        button.BackColor = color;
        button.ForeColor = Color.White;
        button.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);
        button.Cursor = Cursors.Hand;
        button.Margin = new Padding(8, 0, 0, 0);
    }

    private void AddDownload()
    {
        var raw = _urlBox.Text.Trim();
        if (!Uri.TryCreate(raw, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            MessageBox.Show(this, "Enter a valid HTTP or HTTPS download URL.", "Invalid URL",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var suggested = Path.GetFileName(uri.LocalPath);
        if (string.IsNullOrWhiteSpace(suggested)) suggested = "download.bin";

        using var dialog = new SaveFileDialog { FileName = suggested, Title = "Save downloaded file" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        var id = _nextId++;
        var row = _grid.Rows.Add(Path.GetFileName(dialog.FileName), "Unknown", "0%", "--", "Queued");
        _grid.Rows[row].Tag = new DownloadEntry(id, uri, dialog.FileName);
        _urlBox.Clear();
        _status.Text = $"Added: {suggested}";
    }

    private async Task StartSelectedAsync()
    {
        if (_grid.SelectedRows.Count == 0)
        {
            MessageBox.Show(this, "Select a queued download first.", "No selection",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var entry = _grid.SelectedRows[0].Tag as DownloadEntry;
        if (entry is null || _active.ContainsKey(entry.Id)) return;

        var cts = new CancellationTokenSource();
        _active[entry.Id] = cts;
        SetCell(entry.Id, 4, "Connecting");
        _status.Text = "Starting download...";

        try
        {
            using var response = await _http.GetAsync(entry.Url, HttpCompletionOption.ResponseHeadersRead, cts.Token);
            response.EnsureSuccessStatusCode();

            var total = response.Content.Headers.ContentLength;
            SetCell(entry.Id, 1, total.HasValue ? FormatBytes(total.Value) : "Unknown");
            var tempPath = entry.Destination + ".tfdownload";

            await using var input = await response.Content.ReadAsStreamAsync(cts.Token);
            await using var output = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, true);
            var buffer = new byte[81920];
            long received = 0;
            var watch = Stopwatch.StartNew();
            long lastBytes = 0;
            long lastTick = 0;

            SetCell(entry.Id, 4, "Downloading");
            while (true)
            {
                var read = await input.ReadAsync(buffer, cts.Token);
                if (read == 0) break;
                await output.WriteAsync(buffer.AsMemory(0, read), cts.Token);
                received += read;

                var now = watch.ElapsedMilliseconds;
                if (now - lastTick >= 500)
                {
                    var speed = (received - lastBytes) * 1000d / Math.Max(1, now - lastTick);
                    var percent = total is > 0 ? $"{received * 100d / total.Value:0.0}%" : FormatBytes(received);
                    SetCell(entry.Id, 2, percent);
                    SetCell(entry.Id, 3, $"{FormatBytes((long)speed)}/s");
                    lastBytes = received;
                    lastTick = now;
                }
            }

            await output.FlushAsync(cts.Token);
            if (File.Exists(entry.Destination)) File.Delete(entry.Destination);
            File.Move(tempPath, entry.Destination);
            SetCell(entry.Id, 2, "100%");
            SetCell(entry.Id, 3, "--");
            SetCell(entry.Id, 4, "Completed");
            _status.Text = $"Completed: {Path.GetFileName(entry.Destination)}";
        }
        catch (OperationCanceledException)
        {
            SetCell(entry.Id, 4, "Cancelled");
            _status.Text = "Download cancelled.";
        }
        catch (Exception ex)
        {
            SetCell(entry.Id, 4, "Failed");
            _status.Text = ex.Message;
            MessageBox.Show(this, ex.Message, "Download failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _active.Remove(entry.Id);
            cts.Dispose();
        }
    }

    private void CancelSelected()
    {
        if (_grid.SelectedRows.Count == 0) return;
        if (_grid.SelectedRows[0].Tag is DownloadEntry entry && _active.TryGetValue(entry.Id, out var cts))
            cts.Cancel();
    }

    private void SetCell(int id, int column, string value)
    {
        if (IsDisposed || !IsHandleCreated) return;
        if (InvokeRequired)
        {
            BeginInvoke(new Action(() => SetCell(id, column, value)));
            return;
        }

        foreach (DataGridViewRow row in _grid.Rows)
        {
            if (row.Tag is DownloadEntry item && item.Id == id)
            {
                row.Cells[column].Value = value;
                break;
            }
        }
    }

    private static string FormatBytes(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        double value = Math.Max(0, bytes);
        var unit = 0;
        while (value >= 1024 && unit < units.Length - 1) { value /= 1024; unit++; }
        return $"{value:0.##} {units[unit]}";
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        foreach (var cts in _active.Values) cts.Cancel();
        _http.Dispose();
        base.OnFormClosed(e);
    }

    private sealed record DownloadEntry(int Id, Uri Url, string Destination);
}
