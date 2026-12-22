using System.Windows;
using System.Windows.Controls;
using ReelTuck.App.Services;
using ReelTuck.Core;
using Ui = Wpf.Ui.Controls;

namespace ReelTuck.App.Controls;

/// <summary>Bảng "Sức khỏe công cụ": yt-dlp, ffmpeg, JS runtime — badge Xanh/Vàng/Đỏ + hướng dẫn khắc phục.</summary>
public partial class ToolHealthPanel : UserControl
{
    private const string NodeDownloadUrl = "https://nodejs.org/en/download";
    private AppHost? _host;

    public ToolHealthPanel() => InitializeComponent();

    public void Attach(AppHost host)
    {
        _host = host;
        host.HealthChanged += (_, _) => Render();
        host.UpdateStateChanged += (_, _) => Render();
        Render();
    }

    private async void Check_Click(object sender, RoutedEventArgs e)
    {
        if (_host == null) return;
        UpdateInfo.IsOpen = false;
        await _host.RefreshHealthAsync();
    }

    private void Render()
    {
        if (_host == null) return;
        var checking = _host.IsCheckingHealth;
        CheckButton.IsEnabled = !checking;
        CheckButton.Content = checking ? "Đang kiểm tra..." : "Kiểm tra ngay";

        var items = _host.LatestHealth;
        SummaryText.Text = items == null
            ? (checking ? "Đang kiểm tra các công cụ, chỉ mất vài giây..." : "Chưa kiểm tra.")
            : items.All(h => h.Level == HealthLevel.Ok)
                ? $"Mọi thứ đã sẵn sàng. Kiểm tra lúc {_host.LastHealthCheck:HH:mm}."
                : $"Có {items.Count(h => h.Level != HealthLevel.Ok)} mục cần chú ý. Kiểm tra lúc {_host.LastHealthCheck:HH:mm}.";

        Rows.Children.Clear();
        if (items == null) return;
        foreach (var h in items) Rows.Children.Add(BuildRow(h));
    }

    private Style S(string key) => (Style)FindResource(key);

    private UIElement BuildRow(ToolHealth h)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        // Badge trạng thái Xanh / Vàng / Đỏ
        var (label, fg, bg, icon) = h.Level switch
        {
            HealthLevel.Ok => ("Tốt", "SystemFillColorSuccessBrush", "SystemFillColorSuccessBackgroundBrush", Ui.SymbolRegular.CheckmarkCircle16),
            HealthLevel.Warning => ("Cần chú ý", "SystemFillColorCautionBrush", "SystemFillColorCautionBackgroundBrush", Ui.SymbolRegular.Warning16),
            _ => ("Thiếu", "SystemFillColorCriticalBrush", "SystemFillColorCriticalBackgroundBrush", Ui.SymbolRegular.ErrorCircle16),
        };
        var badgeContent = new StackPanel { Orientation = Orientation.Horizontal };
        var badgeIcon = new Ui.SymbolIcon { Symbol = icon, Filled = true, FontSize = 14 };
        badgeIcon.SetResourceReference(ForegroundProperty, fg);
        var badgeText = new TextBlock { Text = label, FontSize = 12, FontWeight = FontWeights.SemiBold, Margin = new Thickness(5, 0, 0, 0) };
        badgeText.SetResourceReference(TextBlock.ForegroundProperty, "TextFillColorPrimaryBrush");
        badgeContent.Children.Add(badgeIcon);
        badgeContent.Children.Add(badgeText);
        var badge = new Border { CornerRadius = new CornerRadius(12), Padding = new Thickness(9, 3, 10, 3), Width = 104, VerticalAlignment = VerticalAlignment.Top, Child = badgeContent };
        badge.SetResourceReference(Border.BackgroundProperty, bg);
        grid.Children.Add(badge);

        // Tên + phiên bản + mô tả + hướng dẫn
        var info = new StackPanel { Margin = new Thickness(14, 0, 12, 0) };
        var titleRow = new StackPanel { Orientation = Orientation.Horizontal };
        titleRow.Children.Add(new TextBlock { Text = h.Name, Style = S("BodyText"), FontWeight = FontWeights.SemiBold });
        if (h.Key == ToolHealthService.KeyYtDlp)
        {
            titleRow.Children.Add(new Button
            {
                Style = S("HelpButton"),
                CommandParameter = "faq-outdated",
                ToolTip = "yt-dlp là công cụ tải video bên trong ReelTuck. Khi tải bị lỗi dù link vẫn xem được, hãy cập nhật yt-dlp.",
            });
        }
        if (h.Version != null)
        {
            var ver = new TextBlock { Text = h.Version, FontSize = 11.5, FontFamily = (System.Windows.Media.FontFamily)FindResource("MonoFont") };
            ver.SetResourceReference(TextBlock.ForegroundProperty, "TextFillColorSecondaryBrush");
            titleRow.Children.Add(new Border { Style = S("Pill"), Padding = new Thickness(8, 1, 8, 1), Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Child = ver });
        }
        info.Children.Add(titleRow);
        info.Children.Add(new TextBlock { Text = h.Purpose, Style = S("CaptionText"), Margin = new Thickness(0, 2, 0, 0) });
        var status = new TextBlock { Text = h.Status, Style = S("SecondaryText"), Margin = new Thickness(0, 4, 0, 0) };
        if (h.Level != HealthLevel.Ok) status.SetResourceReference(TextBlock.ForegroundProperty, "TextFillColorPrimaryBrush");
        info.Children.Add(status);
        if (h.Fix != null)
            info.Children.Add(new TextBlock { Text = "Cách khắc phục: " + h.Fix, Style = S("SecondaryText"), Margin = new Thickness(0, 2, 0, 0) });
        if (h.Path != null)
            info.Children.Add(new TextBlock { Text = h.Path, Style = S("CaptionText"), Margin = new Thickness(0, 4, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis, TextWrapping = TextWrapping.NoWrap, ToolTip = h.Path });
        Grid.SetColumn(info, 1);
        grid.Children.Add(info);

        // Nút hành động
        var actions = new StackPanel { VerticalAlignment = VerticalAlignment.Top };
        switch (h.Key)
        {
            case ToolHealthService.KeyYtDlp:
                var updating = _host!.IsUpdatingYtDlp;
                var update = new Ui.Button
                {
                    Content = updating ? "Đang cập nhật..." : (h.Path == null ? "Tải về ngay" : "Cập nhật ngay"),
                    Icon = new Ui.SymbolIcon { Symbol = Ui.SymbolRegular.ArrowSync24 },
                    Appearance = h.Level == HealthLevel.Ok ? Ui.ControlAppearance.Secondary : Ui.ControlAppearance.Primary,
                    IsEnabled = !updating,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                };
                update.Click += Update_Click;
                actions.Children.Add(update);
                break;
            case ToolHealthService.KeyFfmpeg when h.Level != HealthLevel.Ok:
                actions.Children.Add(ActionButton("Sao chép lệnh cài", Ui.SymbolRegular.Copy24, () =>
                {
                    var ok = Shell.SetClipboardText("winget install Gyan.FFmpeg");
                    ShowInfo(ok ? "Đã sao chép lệnh cài ffmpeg" : "Chưa sao chép được",
                        ok ? "Mở Terminal (bấm chuột phải nút Start → Terminal), dán lệnh rồi nhấn Enter. Cài xong bấm Kiểm tra ngay." : "Hãy thử lại.",
                        ok ? Ui.InfoBarSeverity.Success : Ui.InfoBarSeverity.Warning);
                }));
                actions.Children.Add(ActionButton("Xem hướng dẫn", Ui.SymbolRegular.BookOpen24, () => _host!.Navigate(PageKey.Guide, "faq-noaudio")));
                break;
            case ToolHealthService.KeyJs when h.Level != HealthLevel.Ok:
                actions.Children.Add(ActionButton("Tải Node.js", Ui.SymbolRegular.Open24, () => Shell.OpenUrl(NodeDownloadUrl)));
                actions.Children.Add(ActionButton("Xem hướng dẫn", Ui.SymbolRegular.BookOpen24, () => _host!.Navigate(PageKey.Guide, "faq-jsruntime")));
                break;
        }
        Grid.SetColumn(actions, 2);
        grid.Children.Add(actions);

        return new Border { Style = S("SubtleBox"), Padding = new Thickness(16, 14, 16, 14), Margin = new Thickness(0, 0, 0, 8), Child = grid };
    }

    private static Ui.Button ActionButton(string text, Ui.SymbolRegular icon, Action onClick)
    {
        var b = new Ui.Button { Content = text, Icon = new Ui.SymbolIcon { Symbol = icon }, Margin = new Thickness(0, 0, 0, 6), HorizontalAlignment = HorizontalAlignment.Stretch };
        b.Click += (_, _) => onClick();
        return b;
    }

    private async void Update_Click(object sender, RoutedEventArgs e)
    {
        if (_host == null) return;
        UpdateInfo.IsOpen = false;
        var r = await _host.UpdateYtDlpAsync();
        ShowInfo(r.Success ? "Cập nhật xong" : "Cập nhật chưa thành công", r.Message,
            r.Success ? Ui.InfoBarSeverity.Success : Ui.InfoBarSeverity.Error);
    }

    private void ShowInfo(string title, string message, Ui.InfoBarSeverity severity)
    {
        UpdateInfo.Title = title;
        UpdateInfo.Message = message;
        UpdateInfo.Severity = severity;
        UpdateInfo.IsOpen = true;
    }
}
