using System.ComponentModel;
using System.Windows;
using ReelTuck.Core;
using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;

namespace ReelTuck.App.Services;

public enum PageKey { Download, History, Guide, Settings }

/// <summary>Các dịch vụ dùng chung của ứng dụng + sự kiện điều hướng giữa các màn hình.</summary>
public sealed class AppHost
{
    private Task<IReadOnlyList<ToolHealth>>? _healthTask;
    private bool _watchingSystemTheme;

    public AppHost()
    {
        Health = new ToolHealthService(Tools);
        YtDlp = new YtDlpBootstrapper(Tools);
        Downloader = new DownloadService(Tools);
    }

    public SettingsStore Settings { get; } = new();
    public HistoryStore History { get; } = new();
    public ToolLocator Tools { get; } = new();
    public ToolHealthService Health { get; }
    public YtDlpBootstrapper YtDlp { get; }
    public DownloadService Downloader { get; }

    // ---------- Điều hướng ----------
    public event Action<PageKey, string?>? NavigationRequested;
    public void Navigate(PageKey page, string? anchor = null) => NavigationRequested?.Invoke(page, anchor);

    public event Action<string, VideoQuality>? RedownloadRequested;
    public void Redownload(HistoryEntry entry) => RedownloadRequested?.Invoke(entry.Url, entry.Quality);

    // ---------- Cài đặt ----------
    public event EventHandler? SettingsChanged;
    public void SaveSettings()
    {
        Settings.Save();
        SettingsChanged?.Invoke(this, EventArgs.Empty);
    }

    public void ApplyTheme(AppTheme theme, Window window)
    {
        if (theme == AppTheme.System)
        {
            ApplicationThemeManager.ApplySystemTheme(true);
            if (!_watchingSystemTheme)
            {
                SystemThemeWatcher.Watch(window, WindowBackdropType.Mica, true);
                _watchingSystemTheme = true;
            }
            return;
        }

        if (_watchingSystemTheme)
        {
            SystemThemeWatcher.UnWatch(window);
            _watchingSystemTheme = false;
        }
        ApplicationThemeManager.Apply(theme == AppTheme.Dark ? ApplicationTheme.Dark : ApplicationTheme.Light, WindowBackdropType.Mica, true);
    }

    // ---------- Sức khỏe công cụ ----------
    public IReadOnlyList<ToolHealth>? LatestHealth { get; private set; }
    public DateTime? LastHealthCheck { get; private set; }
    public bool IsCheckingHealth => _healthTask is { IsCompleted: false };
    public event EventHandler? HealthChanged;

    public ToolHealth? GetHealth(string key) => LatestHealth?.FirstOrDefault(h => h.Key == key);

    public Task<IReadOnlyList<ToolHealth>> RefreshHealthAsync()
    {
        if (_healthTask is { IsCompleted: false }) return _healthTask;
        _healthTask = DoRefreshHealthAsync();
        HealthChanged?.Invoke(this, EventArgs.Empty);
        return _healthTask;
    }

    private async Task<IReadOnlyList<ToolHealth>> DoRefreshHealthAsync()
    {
        try
        {
            var result = await Health.CheckAllAsync();
            LatestHealth = result;
            LastHealthCheck = DateTime.Now;
            return result;
        }
        finally
        {
            // Chờ 1 nhịp để IsCheckingHealth (dựa trên _healthTask) đã chuyển sang hoàn tất
            _ = Application.Current.Dispatcher.InvokeAsync(() => HealthChanged?.Invoke(this, EventArgs.Empty));
        }
    }

    // ---------- Cập nhật yt-dlp ----------
    public bool IsUpdatingYtDlp { get; private set; }
    public event EventHandler? UpdateStateChanged;

    public async Task<UpdateResult> UpdateYtDlpAsync(Action<string>? log = null)
    {
        if (IsUpdatingYtDlp) return new UpdateResult(false, "Đang cập nhật, vui lòng đợi...");
        IsUpdatingYtDlp = true;
        UpdateStateChanged?.Invoke(this, EventArgs.Empty);
        try
        {
            return await YtDlp.UpdateAsync(log, CancellationToken.None);
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or UnauthorizedAccessException
                                      or TaskCanceledException or Win32Exception)
        {
            return new UpdateResult(false, "Không cập nhật được yt-dlp. Hãy kiểm tra kết nối mạng rồi thử lại. (" + ex.Message + ")");
        }
        finally
        {
            IsUpdatingYtDlp = false;
            UpdateStateChanged?.Invoke(this, EventArgs.Empty);
            _ = RefreshHealthAsync();
        }
    }
}
