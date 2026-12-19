using System.ComponentModel;
using TFDownloadManager.Core;
using TFDownloadManager.Models;

namespace TFDownloadManager;

public sealed class MainForm : Form
{
    private readonly DownloadEngine _engine = new();
    private readonly BindingList<DownloadItem> _items = new();
    private readonly BrowserBridge _bridge;
    private readonly DataGridView _grid = new();
    private readonly Label _status = new();
    private readonly int _connections = 16;

    public MainForm()
    {
        Text = "TF Download Manager v0.3";
        Size = new Size(1250, 760);
        MinimumSize = new Size(950, 600);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(8, 10, 28);
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 9.5f);

        var header = new Label
        {
            Text = "TF DOWNLOAD MANAGER  |  v0.3",
            Dock = DockStyle.Top,
            Height = 66,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(22, 0, 0, 0),
            Font = new Font("Segoe UI", 18, FontStyle.Bold),
            ForeColor = Color.FromArgb(0, 225, 255),
            BackColor = Color.FromArgb(15, 18, 45)
        };
        Controls.Add(header);

        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top, Height = 62, Padding = new Padding(12),
            BackColor = Color.FromArgb(12, 15, 38), WrapContents = false
        };
        AddButton(toolbar, "＋ Add URL", AddUrl, Color.FromArgb(100, 55, 190));
        AddButton(toolbar, "▶ Resume", ResumeSelected, Color.FromArgb(0, 135, 125));
        AddButton(toolbar, "Ⅱ Pause", PauseSelected, Color.FromArgb(160, 50, 150));
        AddButton(toolbar, "✕ Remove", RemoveSelected, Color.FromArgb(150, 45, 75));
        Controls.Add(toolbar);

        _grid.Dock = DockStyle.Fill;
        _grid.BackgroundColor = Color.FromArgb(9, 12, 30);
        _grid.BorderStyle = BorderStyle.None;
        _grid.EnableHeadersVisualStyles = false;
        _grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(30, 34, 68);
        _grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        _grid.DefaultCellStyle.BackColor = Color.FromArgb(17, 20, 43);
        _grid.DefaultCellStyle.ForeColor = Color.White;
        _grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(70, 50, 115);
        _grid.DefaultCellStyle.SelectionForeColor = Color.White;
        _grid.RowHeadersVisible = false;
        _grid.AutoGenerateColumns = false;
        _grid.AllowUserToAddRows = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        AddColumn("FileName", "File name");
        AddColumn("SizeText", "Size");
        AddColumn("DownloadedText", "Downloaded");
        AddColumn("Progress", "Progress %");
        AddColumn("SpeedText", "Speed");
        AddColumn("Status", "Status");
        _grid.DataSource = _items;
        Controls.Add(_grid);

        _status.Dock = DockStyle.Bottom;
        _status.Height = 34;
        _status.Padding = new Padding(14, 8, 0, 0);
        _status.BackColor = Color.FromArgb(15, 18, 45);
        _status.ForeColor = Color.FromArgb(0, 225, 190);
        _status.Text = "Ready. Add a direct HTTP/HTTPS URL to begin.";
        Controls.Add(_status);

        _bridge = new BrowserBridge(OnBrowserDownload);
        _bridge.Start();
        FormClosed += (_, _) =>
        {
            _bridge.Dispose();
            foreach (var item in _items) item.Cancellation?.Cancel();
        };
    }

    private void AddColumn(string property, string heading) =>
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = property, HeaderText = heading,
            SortMode = DataGridViewColumnSortMode.NotSortable
        });

    private static void AddButton(FlowLayoutPanel panel, string caption, Action action, Color color)
    {
        var button = new Button
        {
            Text = caption, Width = 125, Height = 38, FlatStyle = FlatStyle.Flat,
            BackColor = color, ForeColor = Color.White, Font = new Font("Segoe UI", 9, FontStyle.Bold),
            Margin = new Padding(4, 0, 4, 0), Cursor = Cursors.Hand
        };
        button.FlatAppearance.BorderSize = 0;
        button.Click += (_, _) => action();
        panel.Controls.Add(button);
    }

    private void AddUrl()
    {
        using var dialog = new Form
        {
            Text = "Add download URL", Size = new Size(650, 170),
            StartPosition = FormStartPosition.CenterParent, BackColor = BackColor,
            ForeColor = ForeColor, FormBorderStyle = FormBorderStyle.FixedDialog
        };
        var input = new TextBox { Left = 16, Top = 18, Width = 595, PlaceholderText = "https://example.com/file.zip" };
        var ok = new Button { Text = "Continue", Left = 495, Top = 58, Width = 116, DialogResult = DialogResult.OK };
        dialog.Controls.AddRange([input, ok]);
        dialog.AcceptButton = ok;
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        if (!Uri.TryCreate(input.Text.Trim(), UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            MessageBox.Show(this, "Enter a valid HTTP or HTTPS URL.");
            return;
        }
        string fileName = Uri.UnescapeDataString(Path.GetFileName(uri.LocalPath));
        if (string.IsNullOrWhiteSpace(fileName)) fileName = "download.bin";
        using var save = new SaveFileDialog { FileName = fileName, Title = "Save download as" };
        if (save.ShowDialog(this) != DialogResult.OK) return;
        var item = new DownloadItem { Url = uri.ToString(), FileName = Path.GetFileName(save.FileName), SavePath = save.FileName };
        _items.Add(item);
        Start(item);
    }

    private void OnBrowserDownload(string url, string? suggestedName)
    {
        if (IsDisposed || !IsHandleCreated) return;
        BeginInvoke(new Action(() =>
        {
            string name = Path.GetFileName((suggestedName ?? "").Replace('\\', '/'));
            if (string.IsNullOrWhiteSpace(name)) name = "browser-download.bin";
            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, name);
            int n = 1;
            while (File.Exists(path) || _items.Any(x => x.SavePath.Equals(path, StringComparison.OrdinalIgnoreCase)))
                path = Path.Combine(folder, $"{Path.GetFileNameWithoutExtension(name)} ({n++}){Path.GetExtension(name)}");
            var item = new DownloadItem { Url = url, FileName = Path.GetFileName(path), SavePath = path };
            _items.Add(item);
            Start(item);
        }));
    }

    private DownloadItem? Selected => _grid.CurrentRow?.DataBoundItem as DownloadItem;
    private void ResumeSelected() { if (Selected is { } item) Start(item); }
    private void PauseSelected() { if (Selected is { } item) item.Cancellation?.Cancel(); }
    private void RemoveSelected()
    {
        if (Selected is not { } item) return;
        item.Cancellation?.Cancel();
        _items.Remove(item);
    }

    private void Start(DownloadItem item)
    {
        if (item.Status == DownloadStatus.Downloading) return;
        item.Cancellation?.Dispose();
        item.Cancellation = new CancellationTokenSource();
        item.Status = DownloadStatus.Downloading;
        var progress = new Progress<DownloadItem>(_ =>
        {
            _grid.Refresh();
            _status.Text = $"{item.FileName}  |  {item.DownloadedText} / {item.SizeText}  |  {item.SpeedText}";
        });
        item.Worker = Task.Run(async () =>
        {
            try { await _engine.RunAsync(item, _connections, progress, item.Cancellation.Token); }
            catch (OperationCanceledException) { item.Status = DownloadStatus.Paused; }
            catch (Exception ex)
            {
                item.Status = DownloadStatus.Failed;
                item.Error = ex.Message;
                if (!IsDisposed) BeginInvoke(new Action(() => MessageBox.Show(this, ex.Message, "Download failed", MessageBoxButtons.OK, MessageBoxIcon.Warning)));
            }
            finally
            {
                item.BytesPerSecond = 0;
                if (!IsDisposed) BeginInvoke(new Action(() => { _grid.Refresh(); _status.Text = $"{item.FileName}: {item.Status}"; }));
            }
        });
        _grid.Refresh();
    }
}