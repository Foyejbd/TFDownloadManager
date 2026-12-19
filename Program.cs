using System;
using System.IO;
using System.Windows.Forms;

namespace TFDownloadManager;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        string logDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "TFDownloadManager");
        string logPath = Path.Combine(logDirectory, "startup.log");

        try
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (_, e) => LogAndShow(e.Exception, logDirectory, logPath);
            AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            {
                if (e.ExceptionObject is Exception ex)
                    LogAndShow(ex, logDirectory, logPath);
            };

            ApplicationConfiguration.Initialize();
            Application.Run(new MainForm());
        }
        catch (Exception ex)
        {
            LogAndShow(ex, logDirectory, logPath);
        }
    }

    private static void LogAndShow(Exception ex, string directory, string path)
    {
        string message = ex.ToString();
        try
        {
            Directory.CreateDirectory(directory);
            File.AppendAllText(path, $"[{DateTimeOffset.Now:O}]\r\n{message}\r\n\r\n");
        }
        catch { }

        try
        {
            MessageBox.Show(
                $"TF Download Manager could not start.\r\n\r\n{ex.Message}\r\n\r\nDiagnostic log: {path}",
                "TF Download Manager startup error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        catch { }
    }
}