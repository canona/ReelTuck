using System.Windows;
using System.Windows.Threading;
using ReelTuck.App.Services;
using ReelTuck.Core;

namespace ReelTuck.App;

public partial class App : Application
{
    public static AppHost Host { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnUnhandledException;

        Host = new AppHost();
        var window = new MainWindow(Host);
        MainWindow = window;
        Host.ApplyTheme(Host.Settings.Current.Theme, window);
        window.Show();

        _ = Host.RefreshHealthAsync();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        // Lưới an toàn cuối cùng: không để sót yt-dlp/ffmpeg chạy ngầm sau khi thoát
        ProcessRunner.TerminateAll();
        Host?.Settings.Save();
        base.OnExit(e);
    }

    private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        try
        {
            Directory.CreateDirectory(ToolLocator.DataDir);
            File.AppendAllText(Path.Combine(ToolLocator.DataDir, "error.log"), $"[{DateTime.Now:O}] {e.Exception}\n\n");
        }
        catch (IOException) { }

        e.Handled = true;
        _ = Dialogs.InfoAsync("Đã xảy ra lỗi",
            "ReelTuck gặp sự cố ngoài dự kiến nhưng vẫn tiếp tục chạy.\n\nChi tiết: " + e.Exception.Message);
    }
}
