using System.Collections.Concurrent;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using ReelTuck.App.Services;
using ReelTuck.Core;
using Microsoft.Win32;
using Ui = Wpf.Ui.Controls;

namespace ReelTuck.App.Pages;

public partial class DownloadPage : UserControl
{
    private enum ViewState { Idle, Running, Success, Error }

    private const int MaxLogChars = 400_000;

    private readonly AppHost _host;
    private readonly ConcurrentQueue<string> _pendingLog = new();
    private readonly StringBuilder _fullLog = new();
    private readonly DispatcherTimer _logTimer;

    private CancellationTokenSource? _cts;
    private ViewState _state = ViewState.Idle;
    private VideoPlatform _lastPlatform;
    private DownloadResult? _lastResult;
    private string? _lastFolder;
    private bool _loadingSettings;

    public DownloadPage(AppHost host)
    {
        _host = host;
        InitializeComponent();

        HeaderLogo.Source = BrandAssets.Logo;
        QualityBox.ItemsSource = QualityInfo.All.Select(q => new QualityItem(q)).ToList();
        LoadSettings();
        WelcomeBanner.Visibility = host.Settings.Current.HasSeenWelcome ? Visibility.Collapsed : Visibility.Visible;

        host.HealthChanged += (_, _) => UpdateToolWarning();
        host.SettingsChanged += (_, _) =>
        {
            if (!IsBusy) LoadSettings();
            WelcomeBanner.Visibility = host.Settings.Current.HasSeenWelcome ? Visibility.Collapsed : Visibility.Visible;
        };

        _logTimer = new DispatcherTimer(TimeSpan.FromMilliseconds(150), DispatcherPriority.Background, (_, _) => FlushLog(), Dispatcher);
        _logTimer.Start();

        SetState(ViewState.Idle);
    }

    public bool IsBusy => _cts != null;

    public void OnShown()
    {
        if (!IsBusy && string.IsNullOrWhiteSpace(UrlBox.Text))
            Dispatcher.InvokeAsync(() => UrlBox.Focus(), DispatcherPriority.Input);
    }

    private void LoadSettings()
    {
        _loadingSettings = true;
        var s = _host.Settings.Current;
        FolderBox.Text = s.ResolveDownloadFolder();
        QualityBox.SelectedIndex = Math.Max(0, QualityInfo.All.ToList().IndexOf(s.DefaultQuality));
        _loadingSettings = false;
    }

    private VideoQuality SelectedQuality => (QualityBox.SelectedItem as QualityItem)?.Value ?? VideoQuality.Best;

    // ================= Ô dán link & nhận diện nền tảng =================

    public void PasteFromClipboard()
    {
        if (IsBusy) return;
        var text = Shell.GetClipboardText();
        var check = PlatformDetector.Analyze(text);
        if (!check.IsValid)
        {
            ShowUrlHint(text == null
                ? "Không đọc được bộ nhớ tạm, hãy thử bấm Dán lại."
                : "Chưa thấy link video trong bộ nhớ tạm. Hãy bấm Chia sẻ → Sao chép liên kết trên video trước nhé.");
            UrlBox.Focus();
            return;
        }
        UrlBox.Text = check.Url;
        UrlBox.CaretIndex = UrlBox.Text.Length;
        DownloadButton.Focus();
    }

    private void Paste_Click(object sender, RoutedEventArgs e) => PasteFromClipboard();

    private void UrlBox_TextChanged(object sender, TextChangedEventArgs e) => UpdateBadge();

    private void UpdateBadge()
    {
        UrlHint.Visibility = Visibility.Collapsed;
        var text = UrlBox.Text;
        if (string.IsNullOrWhiteSpace(text))
        {
            PlatformBadge.Visibility = Visibility.Collapsed;
            return;
        }

        var check = PlatformDetector.Analyze(text);
        PlatformBadge.Visibility = Visibility.Visible;
        PlatformDot.StrokeThickness = 0;
        if (!check.IsValid)
        {
            PlatformDot.SetResourceReference(Shape_Fill, "SystemFillColorCriticalBrush");
            PlatformText.Text = "Đây chưa phải đường dẫn video hợp lệ";
            return;
        }

        switch (check.Platform)
        {
            case VideoPlatform.YouTube: SetBrandDot(0xFF, 0x00, 0x33); break;
            case VideoPlatform.Facebook: SetBrandDot(0x18, 0x77, 0xF2); break;
            case VideoPlatform.TikTok: SetBrandDot(0x25, 0xF4, 0xEE, stroke: true); break;
            default: PlatformDot.SetResourceReference(Shape_Fill, "SystemFillColorCautionBrush"); break;
        }
        PlatformText.Text = check.Platform == VideoPlatform.Unknown
            ? "Chưa rõ nền tảng — vẫn có thể thử tải"
            : $"Đã nhận diện: {PlatformInfo.DisplayName(check.Platform)}";
    }

    private static readonly DependencyProperty Shape_Fill = System.Windows.Shapes.Shape.FillProperty;

    private void SetBrandDot(byte r, byte g, byte b, bool stroke = false)
    {
        var brush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(r, g, b));
        brush.Freeze();
        PlatformDot.Fill = brush;
        PlatformDot.StrokeThickness = stroke ? 1.5 : 0;
        if (stroke) PlatformDot.Stroke = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0xFE, 0x2C, 0x55));
    }

    private void ShowUrlHint(string text)
    {
        PlatformBadge.Visibility = Visibility.Collapsed;
        UrlHint.Text = text;
        UrlHint.Visibility = Visibility.Visible;
    }

    private void HowToGetLink_Click(object sender, RoutedEventArgs e)
    {
        var anchor = PlatformDetector.Analyze(UrlBox.Text).Platform switch
        {
            VideoPlatform.YouTube => "getlink-youtube",
            VideoPlatform.Facebook => "getlink-facebook",
            VideoPlatform.TikTok => "getlink-tiktok",
            _ => "getlink",
        };
        _host.Navigate(PageKey.Guide, anchor);
    }

    // ================= Thư mục & chất lượng =================

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFolderDialog { Title = "Chọn thư mục lưu video", InitialDirectory = Directory.Exists(FolderBox.Text) ? FolderBox.Text : KnownFolders.Downloads };
        if (dlg.ShowDialog(Window.GetWindow(this)) == true)
        {
            FolderBox.Text = dlg.FolderName;
            RememberFolder();
        }
    }

    private void FolderBox_LostFocus(object sender, RoutedEventArgs e) => RememberFolder();

    private void RememberFolder()
    {
        var folder = FolderBox.Text.Trim();
        if (folder.Length == 0 || !Path.IsPathRooted(folder)) return;
        var s = _host.Settings.Current;
        var value = string.Equals(folder, KnownFolders.Downloads, StringComparison.OrdinalIgnoreCase) ? null : folder;
        if (s.DownloadFolder == value) return;
        s.DownloadFolder = value;
        _host.Settings.Save();
    }

    private void OpenFolder_Click(object sender, RoutedEventArgs e)
    {
        var folder = FolderBox.Text.Trim();
        if (!Shell.OpenFolder(folder))
            ShowNotice("Thư mục chưa tồn tại", "Thư mục sẽ được tạo tự động khi bạn tải video đầu tiên.", Ui.InfoBarSeverity.Informational);
    }

    private void QualityBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        QualityHint.Text = SelectedQuality switch
        {
            VideoQuality.Best => "Nét nhất mà video có",
            VideoQuality.P1080 => "Xem nét trên máy tính, TV",
            VideoQuality.P720 => "Gọn nhẹ, hợp điện thoại",
            VideoQuality.P480 => "Tải nhanh, tốn ít dung lượng",
            _ => ToolLocator.FfprobeBeside(_host.Tools.Find("ffmpeg.exe")) != null ? "Lưu thành file MP3" : "Lưu thành file M4A",
        };
        if (_loadingSettings || QualityBox.SelectedItem == null) return;
        _host.Settings.Current.DefaultQuality = SelectedQuality;
        _host.Settings.Save();
    }

    // ================= Tải xuống =================

    private async void Download_Click(object sender, RoutedEventArgs e) => await StartDownloadAsync();

    private async void Retry_Click(object sender, RoutedEventArgs e) => await StartDownloadAsync();

    public async void StartFromHistory(string url, VideoQuality quality)
    {
        if (IsBusy)
        {
            ShowNotice("Đang có video được tải", "Hãy đợi lượt tải hiện tại xong hoặc bấm Hủy rồi thử lại.", Ui.InfoBarSeverity.Warning);
            return;
        }
        UrlBox.Text = url;
        QualityBox.SelectedIndex = Math.Max(0, QualityInfo.All.ToList().IndexOf(quality));
        await StartDownloadAsync();
    }

    private async Task StartDownloadAsync()
    {
        if (IsBusy) return;
        Notice.IsOpen = false;

        var check = PlatformDetector.Analyze(UrlBox.Text);
        if (!check.IsValid)
        {
            ShowUrlHint(string.IsNullOrWhiteSpace(UrlBox.Text)
                ? "Hãy dán đường dẫn video vào ô phía trên trước nhé."
                : "Đường dẫn chưa đúng. Hãy sao chép lại link từ nút Chia sẻ của video.");
            UrlBox.Focus();
            return;
        }

        var folder = FolderBox.Text.Trim();
        if (folder.Length == 0) FolderBox.Text = folder = KnownFolders.Downloads;
        try
        {
            if (!Path.IsPathRooted(folder)) throw new IOException();
            Directory.CreateDirectory(folder);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            ShowNotice("Không dùng được thư mục lưu", "Hãy bấm \"Chọn...\" để chọn một thư mục khác (ví dụ Tải về / Downloads).", Ui.InfoBarSeverity.Error);
            return;
        }

        var quality = SelectedQuality;
        _lastPlatform = check.Platform;
        _lastFolder = folder;
        _lastResult = null;
        if (UrlBox.Text != check.Url) UrlBox.Text = check.Url;

        _cts = new CancellationTokenSource();
        var ct = _cts.Token;
        SetBusy(true);
        SetState(ViewState.Running);
        ResetProgress();
        QueueLog($"===== {DateTime.Now:dd/MM/yyyy HH:mm:ss} =====");

        DownloadResult result;
        try
        {
            var ytDlp = _host.YtDlp.FindExisting() ?? await DownloadYtDlpAsync(ct);
            StageText.Text = "Đang lấy thông tin video...";
            var progress = new Progress<DownloadSnapshot>(ApplySnapshot);
            result = await _host.Downloader.DownloadAsync(new DownloadRequest(check.Url, folder, quality), ytDlp, progress, QueueLog, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            QueueLog("> Đã hủy theo yêu cầu.");
            SetState(ViewState.Idle);
            ShowNotice("Đã hủy tải", "Mọi tiến trình tải đã được dừng hẳn. Phần tải dở (đuôi .part) trong thư mục lưu có thể xóa an toàn.", Ui.InfoBarSeverity.Informational);
            return;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException)
        {
            // Không tải được yt-dlp lần đầu (mất mạng / hết thời gian chờ)
            result = new DownloadResult(false, null, null, null, ErrorKind.ToolMissing, ex.Message, -1);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            result = new DownloadResult(false, null, null, null, ErrorKind.Unknown, ex.Message, -1);
        }
        finally
        {
            _cts.Dispose();
            _cts = null;
            SetBusy(false);
            FlushLog();
        }

        _lastResult = result;
        if (result.Success) ShowSuccess(result, quality);
        else ShowError(result.Error, result.ErrorDetail);

        _host.History.Add(new HistoryEntry
        {
            Url = check.Url,
            Platform = check.Platform,
            Quality = quality,
            Success = result.Success,
            Title = result.Title,
            FilePath = result.FilePath,
            Folder = folder,
            SizeBytes = result.FileSize,
            Error = result.Error,
            ErrorMessage = result.ErrorDetail,
        });
    }

    private async Task<string> DownloadYtDlpAsync(CancellationToken ct)
    {
        VideoTitleText.Text = "Chuẩn bị công cụ tải (chỉ lần đầu)";
        StageText.Text = "Đang tải công cụ yt-dlp về máy...";
        QueueLog("> Chưa có yt-dlp.exe, đang tải từ GitHub (chỉ lần đầu)...");
        var p = new Progress<double>(v => SetBar(v));
        var path = await _host.YtDlp.DownloadFreshAsync(p, ct);
        QueueLog("> Đã tải yt-dlp: " + path);
        ResetProgress();
        return path;
    }

    public void CancelDownload() => _cts?.Cancel();

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        if (_cts == null) return;
        CancelButton.IsEnabled = false;
        StageText.Text = "Đang dừng tải...";
        _cts.Cancel();
    }

    // ================= Hiển thị tiến độ =================

    private void ResetProgress()
    {
        Bar.BeginAnimation(RangeBase.ValueProperty, null);
        Bar.Value = 0;
        SetIndeterminate(true);
        VideoTitleText.Text = _lastPlatform == VideoPlatform.Unknown ? "Video của bạn" : $"Video {PlatformInfo.DisplayName(_lastPlatform)}";
        StageText.Text = "Đang chuẩn bị...";
        SpeedText.Text = SizeText.Text = EtaText.Text = "—";
        StageHint.Visibility = Visibility.Collapsed;
        StageIcon.Symbol = Ui.SymbolRegular.ArrowDownload24;
    }

    private void SetIndeterminate(bool on)
    {
        Bar.IsIndeterminate = on;
        BusyRing.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
        if (on) PercentText.Text = "";
    }

    private void SetBar(double percent)
    {
        SetIndeterminate(false);
        Bar.BeginAnimation(RangeBase.ValueProperty,
            new DoubleAnimation(percent, TimeSpan.FromMilliseconds(260)) { EasingFunction = new QuadraticEase() });
        PercentText.Text = ViFormat.Percent(percent);
    }

    private void ApplySnapshot(DownloadSnapshot s)
    {
        if (_state != ViewState.Running) return; // tin nhắn tiến độ đến muộn sau khi đã xong

        if (!string.IsNullOrEmpty(s.Title)) VideoTitleText.Text = s.Title;
        StageText.Text = StageLabel(s);

        if (s.Percent is { } p) SetBar(p);
        else SetIndeterminate(true);

        SpeedText.Text = s.SpeedBytesPerSecond is { } sp ? ViFormat.Speed(sp) : "—";
        SizeText.Text = s switch
        {
            { DownloadedBytes: { } d, TotalBytes: { } t } => $"{ViFormat.Bytes(d)} / {ViFormat.Bytes(t)}",
            { DownloadedBytes: { } d } => ViFormat.Bytes(d),
            _ => "—",
        };
        EtaText.Text = s.Eta is { } eta ? ViFormat.Eta(eta) : "—";

        StageIcon.Symbol = s.Stage switch
        {
            DownloadStage.Merging => Ui.SymbolRegular.VideoClip24,
            DownloadStage.ConvertingAudio => Ui.SymbolRegular.MusicNote224,
            DownloadStage.Finalizing => Ui.SymbolRegular.Checkmark24,
            _ => Ui.SymbolRegular.ArrowDownload24,
        };

        var hint = s.Stage switch
        {
            DownloadStage.FetchingInfo => "Thường chỉ mất vài giây.",
            DownloadStage.Merging => "Bước này có thể mất từ vài giây đến vài phút tùy độ dài video. Bạn đừng tắt ứng dụng nhé.",
            DownloadStage.ConvertingAudio => "Đang chuyển âm thanh sang MP3, sắp xong rồi.",
            _ => null,
        };
        StageHint.Text = hint ?? "";
        StageHint.Visibility = hint == null ? Visibility.Collapsed : Visibility.Visible;
    }

    private string StageLabel(DownloadSnapshot s)
    {
        var audioOnly = SelectedQuality == VideoQuality.AudioOnly;
        return s.Stage switch
        {
            DownloadStage.Preparing => "Đang chuẩn bị...",
            DownloadStage.FetchingInfo => "Đang lấy thông tin video...",
            DownloadStage.Downloading when s.PartCount > 1 && s.PartIndex == 0 => $"Đang tải phần hình (1/{s.PartCount})...",
            DownloadStage.Downloading when s.PartCount > 1 => $"Đang tải phần tiếng ({s.PartIndex + 1}/{s.PartCount})...",
            DownloadStage.Downloading => audioOnly ? "Đang tải âm thanh..." : "Đang tải video...",
            DownloadStage.Merging => "Đang ghép hình & tiếng thành MP4...",
            DownloadStage.ConvertingAudio => "Đang chuyển sang MP3...",
            DownloadStage.Finalizing => "Đang hoàn thiện file...",
            _ => "Hoàn tất",
        };
    }

    // ================= Kết quả =================

    private void ShowSuccess(DownloadResult r, VideoQuality quality)
    {
        SetState(ViewState.Success);
        DoneFileText.Text = r.FilePath != null ? Path.GetFileName(r.FilePath) : r.Title ?? "Video";
        var size = r.FileSize is { } b ? ViFormat.Bytes(b) + " · " : "";
        DoneInfoText.Text = $"{size}Đã lưu vào {Path.GetDirectoryName(r.FilePath) ?? _lastFolder}";
        OpenVideoButton.Content = quality == VideoQuality.AudioOnly ? "Mở file nhạc" : "Mở video";
        OpenVideoButton.IsEnabled = r.FilePath != null && File.Exists(r.FilePath);
        OpenVideoButton.Focus();
    }

    private void ShowError(ErrorKind kind, string? detail)
    {
        SetState(ViewState.Error);
        var advice = ErrorCatalog.Describe(kind, _lastPlatform);
        ErrorTitle.Text = advice.Title;
        ErrorMessage.Text = advice.Message;
        ErrorDetail.Text = string.IsNullOrWhiteSpace(detail) ? "" : "Chi tiết kỹ thuật: " + detail;
        ErrorDetail.ToolTip = detail;
        ErrorDetail.Visibility = string.IsNullOrWhiteSpace(detail) ? Visibility.Collapsed : Visibility.Visible;
        UpdateButton.Visibility = advice.SuggestUpdate ? Visibility.Visible : Visibility.Collapsed;
        UpdateButton.IsEnabled = true;
        UpdateButton.Content = "Cập nhật yt-dlp";
        UpdateResultText.Visibility = Visibility.Collapsed;
        FixGuideButton.CommandParameter = advice.GuideAnchor;
    }

    private async void UpdateYtDlp_Click(object sender, RoutedEventArgs e)
    {
        UpdateButton.IsEnabled = false;
        UpdateButton.Content = "Đang cập nhật...";
        var r = await _host.UpdateYtDlpAsync(QueueLog);
        UpdateButton.Content = "Cập nhật yt-dlp";
        UpdateButton.IsEnabled = true;
        UpdateResultText.Text = r.Success ? r.Message + " Bấm \"Thử lại\" để tải lại video." : r.Message;
        UpdateResultText.SetResourceReference(TextBlock.ForegroundProperty,
            r.Success ? "SystemFillColorSuccessBrush" : "SystemFillColorCriticalBrush");
        UpdateResultText.Visibility = Visibility.Visible;
    }

    private void OpenVideo_Click(object sender, RoutedEventArgs e)
    {
        if (_lastResult?.FilePath is { } f && Shell.OpenFile(f)) return;
        ShowNotice("Không mở được file", "File có thể đã bị di chuyển hoặc xóa. Hãy bấm Mở thư mục để kiểm tra.", Ui.InfoBarSeverity.Warning);
    }

    private void OpenResultFolder_Click(object sender, RoutedEventArgs e) =>
        Shell.OpenFolder(_lastFolder ?? FolderBox.Text, _lastResult?.FilePath);

    private void DownloadAnother_Click(object sender, RoutedEventArgs e)
    {
        UrlBox.Clear();
        SetState(ViewState.Idle);
        UrlBox.Focus();
    }

    // ================= Trạng thái giao diện =================

    private void SetState(ViewState state)
    {
        _state = state;
        IdleCard.Visibility = state == ViewState.Idle ? Visibility.Visible : Visibility.Collapsed;
        ProgressCard.Visibility = state == ViewState.Running ? Visibility.Visible : Visibility.Collapsed;
        SuccessCard.Visibility = state == ViewState.Success ? Visibility.Visible : Visibility.Collapsed;
        ErrorCard.Visibility = state == ViewState.Error ? Visibility.Visible : Visibility.Collapsed;
        var shown = state switch
        {
            ViewState.Running => ProgressCard,
            ViewState.Success => SuccessCard,
            ViewState.Error => ErrorCard,
            _ => (FrameworkElement)IdleCard,
        };
        Anim.FadeIn(shown, 200);
    }

    private void SetBusy(bool busy)
    {
        DownloadButton.IsEnabled = !busy;
        CancelButton.IsEnabled = busy;
        PasteButton.IsEnabled = !busy;
        BrowseButton.IsEnabled = !busy;
        QualityBox.IsEnabled = !busy;
        UrlBox.IsReadOnly = busy;
        FolderBox.IsReadOnly = busy;
    }

    private void ShowNotice(string title, string message, Ui.InfoBarSeverity severity)
    {
        Notice.Title = title;
        Notice.Message = message;
        Notice.Severity = severity;
        Notice.IsOpen = true;
    }

    private void UpdateToolWarning()
    {
        var msgs = new List<string>();
        if (_host.GetHealth(ToolHealthService.KeyFfmpeg) is { Level: HealthLevel.Missing })
            msgs.Add("Máy chưa có ffmpeg nên video chỉ tải được tối đa khoảng 360p và không xuất được MP3.");
        if (_host.GetHealth(ToolHealthService.KeyJs) is { Level: not HealthLevel.Ok })
            msgs.Add("Máy chưa có JS runtime phù hợp (vd Node.js 22 trở lên) nên YouTube có thể không tải được.");

        ToolWarning.IsOpen = msgs.Count > 0;
        if (msgs.Count == 0) return;
        ToolWarning.Title = "Cần bổ sung công cụ";
        ToolWarning.Message = string.Join(" ", msgs);
        ToolWarning.Content ??= new Ui.Button
        {
            Content = "Xem cách khắc phục",
            Margin = new Thickness(0, 4, 0, 0),
            Command = AppCommands.OpenHelp,
            CommandParameter = "health",
        };
    }

    private void WelcomeGuide_Click(object sender, RoutedEventArgs e)
    {
        DismissWelcome();
        _host.Navigate(PageKey.Guide, "quickstart");
    }

    private void WelcomeClose_Click(object sender, RoutedEventArgs e) => DismissWelcome();

    private void DismissWelcome()
    {
        WelcomeBanner.Visibility = Visibility.Collapsed;
        _host.Settings.Current.HasSeenWelcome = true;
        _host.Settings.Save();
    }

    // ================= Nhật ký kỹ thuật =================

    private void QueueLog(string line) => _pendingLog.Enqueue(line);

    private void FlushLog()
    {
        if (_pendingLog.IsEmpty) return;
        var sb = new StringBuilder();
        while (_pendingLog.TryDequeue(out var line)) sb.Append(line).Append(Environment.NewLine);
        var chunk = sb.ToString();
        _fullLog.Append(chunk);
        if (_fullLog.Length > MaxLogChars) _fullLog.Remove(0, _fullLog.Length - MaxLogChars / 2);

        if (LogBox.Text.Length + chunk.Length > MaxLogChars) LogBox.Text = _fullLog.ToString();
        else LogBox.AppendText(chunk);
        LogBox.ScrollToEnd();
    }

    private void CopyLog_Click(object sender, RoutedEventArgs e)
    {
        FlushLog();
        if (_fullLog.Length == 0)
        {
            ShowNotice("Nhật ký đang trống", "Chưa có nội dung nào để sao chép.", Ui.InfoBarSeverity.Informational);
            return;
        }
        var ok = Shell.SetClipboardText(_fullLog.ToString());
        ShowNotice(ok ? "Đã sao chép nhật ký" : "Chưa sao chép được",
            ok ? "Bạn có thể dán (Ctrl+V) vào Zalo, Messenger hoặc email để gửi cho người hỗ trợ." : "Bộ nhớ tạm đang bận, hãy thử lại.",
            ok ? Ui.InfoBarSeverity.Success : Ui.InfoBarSeverity.Warning);
    }

    private void ClearLog_Click(object sender, RoutedEventArgs e)
    {
        _fullLog.Clear();
        LogBox.Clear();
    }
}
