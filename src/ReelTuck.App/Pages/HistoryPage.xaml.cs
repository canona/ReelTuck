using System.Windows;
using System.Windows.Controls;
using ReelTuck.App.Services;
using ReelTuck.Core;

namespace ReelTuck.App.Pages;

/// <summary>Dữ liệu hiển thị cho 1 dòng lịch sử.</summary>
public sealed class HistoryItem(HistoryEntry entry)
{
    public HistoryEntry Entry { get; } = entry;

    public string Title => string.IsNullOrWhiteSpace(Entry.Title) ? Entry.Url : Entry.Title;

    public bool IsSuccess => Entry.Success;

    public bool FileExists { get; } = entry.FilePath != null && File.Exists(entry.FilePath);

    public bool FileMissing => IsSuccess && !FileExists;

    public string Meta
    {
        get
        {
            var parts = new List<string>
            {
                PlatformInfo.DisplayName(Entry.Platform),
                QualityInfo.DisplayName(Entry.Quality),
                Entry.Time.LocalDateTime.ToString("dd/MM/yyyy HH:mm"),
            };
            if (Entry.SizeBytes is { } b) parts.Add(ViFormat.Bytes(b));
            return string.Join("  ·  ", parts);
        }
    }

    public string StatusText => !IsSuccess
        ? "Lỗi: " + ErrorCatalog.Describe(Entry.Error, Entry.Platform).Title
        : FileExists ? "Đã tải xong  ·  " + Path.GetFileName(Entry.FilePath) : "Đã tải xong, nhưng file đã bị di chuyển hoặc xóa";

    public Visibility OpenFileVisibility => FileExists ? Visibility.Visible : Visibility.Collapsed;
}

public partial class HistoryPage : UserControl
{
    private readonly AppHost _host;

    public HistoryPage(AppHost host)
    {
        _host = host;
        InitializeComponent();
        host.History.Changed += (_, _) => { if (IsVisible) Refresh(); };
    }

    public void Refresh()
    {
        var items = _host.History.Items.Select(e => new HistoryItem(e)).ToList();
        List.ItemsSource = items;
        var ok = items.Count(i => i.IsSuccess);
        SummaryText.Text = items.Count == 0
            ? "Danh sách các video bạn đã tải sẽ hiện ở đây."
            : $"{items.Count} lượt tải  ·  {ok} thành công  ·  {items.Count - ok} lỗi";
        EmptyState.Visibility = items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        ClearAllButton.IsEnabled = items.Count > 0;
    }

    private static HistoryItem? ItemOf(object sender) => (sender as FrameworkElement)?.Tag as HistoryItem;

    private void OpenFile_Click(object sender, RoutedEventArgs e)
    {
        if (ItemOf(sender)?.Entry.FilePath is { } f && !Shell.OpenFile(f))
            _ = Dialogs.InfoAsync("Không mở được file", "File có thể đã bị di chuyển hoặc xóa.");
    }

    private void OpenFolder_Click(object sender, RoutedEventArgs e)
    {
        if (ItemOf(sender) is not { } item) return;
        if (!Shell.OpenFolder(item.Entry.Folder, item.Entry.FilePath))
            _ = Dialogs.InfoAsync("Không mở được thư mục", "Thư mục lưu không còn tồn tại:\n" + item.Entry.Folder);
    }

    private void Redownload_Click(object sender, RoutedEventArgs e)
    {
        if (ItemOf(sender) is { } item) _host.Redownload(item.Entry);
    }

    private void Remove_Click(object sender, RoutedEventArgs e)
    {
        if (ItemOf(sender) is { } item)
        {
            _host.History.Remove(item.Entry.Id);
            Refresh();
        }
    }

    private async void ClearAll_Click(object sender, RoutedEventArgs e)
    {
        var ok = await Dialogs.ConfirmAsync("Xóa toàn bộ lịch sử?",
            "Danh sách lịch sử sẽ bị xóa. Các file video đã tải vẫn được giữ nguyên trong máy.",
            "Xóa lịch sử", "Không");
        if (!ok) return;
        _host.History.Clear();
        Refresh();
    }

    private void GoDownload_Click(object sender, RoutedEventArgs e) => _host.Navigate(PageKey.Download);
}
