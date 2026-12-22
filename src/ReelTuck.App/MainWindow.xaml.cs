using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using ReelTuck.App.Pages;
using ReelTuck.App.Services;
using ReelTuck.Core;

namespace ReelTuck.App;

public partial class MainWindow
{
    private readonly AppHost _host;
    private readonly DownloadPage _downloadPage;
    private readonly HistoryPage _historyPage;
    private readonly GuidePage _guidePage;
    private readonly SettingsPage _settingsPage;
    private bool _syncingNav;
    private bool _allowClose;
    private bool _confirmingClose;

    public MainWindow(AppHost host)
    {
        _host = host;
        InitializeComponent();

        Icon = BrandAssets.WindowIcon;           // Taskbar, Alt+Tab
        TitleIcon.Source = BrandAssets.Logo;     // Title bar
        NavLogo.Source = BrandAssets.Logo;
        VersionText.Text = $"Phiên bản {AppInfo.Version}";

        _downloadPage = new DownloadPage(host);
        _historyPage = new HistoryPage(host);
        _guidePage = new GuidePage(host);
        _settingsPage = new SettingsPage(host, this);

        CommandBindings.Add(new CommandBinding(AppCommands.OpenHelp, (_, e) => Navigate(PageKey.Guide, e.Parameter as string)));
        host.NavigationRequested += Navigate;
        host.RedownloadRequested += (url, quality) =>
        {
            Navigate(PageKey.Download);
            _downloadPage.StartFromHistory(url, quality);
        };

        PreviewKeyDown += OnPreviewKeyDown;
        Closing += OnClosing;
        Navigate(PageKey.Download);
    }

    public void Navigate(PageKey key, string? anchor = null)
    {
        FrameworkElement page = key switch
        {
            PageKey.History => _historyPage,
            PageKey.Guide => _guidePage,
            PageKey.Settings => _settingsPage,
            _ => _downloadPage,
        };
        RadioButton nav = key switch
        {
            PageKey.History => NavHistory,
            PageKey.Guide => NavGuide,
            PageKey.Settings => NavSettings,
            _ => NavDownload,
        };

        _syncingNav = true;
        nav.IsChecked = true;
        _syncingNav = false;

        if (!ReferenceEquals(PageHost.Content, page))
        {
            PageHost.Content = page;
            Anim.FadeIn(page);
        }

        switch (key)
        {
            case PageKey.Guide: _guidePage.GoTo(anchor); break;
            case PageKey.History: _historyPage.Refresh(); break;
            case PageKey.Settings: _settingsPage.OnShown(); break;
            case PageKey.Download: _downloadPage.OnShown(); break;
        }
    }

    private void Nav_Checked(object sender, RoutedEventArgs e)
    {
        if (_syncingNav || _downloadPage == null) return;
        Navigate(Enum.Parse<PageKey>((string)((FrameworkElement)sender).Tag));
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        // Ctrl+V ở bất kỳ đâu (khi không gõ trong ô nhập liệu) → dán link vào màn Tải video
        if (e.Key == Key.V && Keyboard.Modifiers == ModifierKeys.Control && Keyboard.FocusedElement is not TextBoxBase)
        {
            Navigate(PageKey.Download);
            _downloadPage.PasteFromClipboard();
            e.Handled = true;
        }
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (_allowClose || !_downloadPage.IsBusy)
        {
            ProcessRunner.TerminateAll();
            return;
        }

        // Hỏi xác nhận SAU khi sự kiện Closing kết thúc: hộp thoại WPF-UI chạy modal đồng bộ,
        // gọi Close() ngay trong Closing sẽ ném InvalidOperationException.
        e.Cancel = true;
        if (_confirmingClose) return;
        _confirmingClose = true;
        Dispatcher.BeginInvoke(new Action(async () =>
        {
            try
            {
                var quit = await Dialogs.ConfirmAsync(
                    "Video đang được tải",
                    "Nếu thoát bây giờ, lượt tải sẽ bị hủy và phần đã tải dở sẽ không dùng được. Bạn có chắc muốn thoát?",
                    "Hủy tải và thoát", "Tiếp tục tải");
                if (!quit) return;

                _downloadPage.CancelDownload();
                ProcessRunner.TerminateAll();
                _allowClose = true;
                Close();
            }
            finally
            {
                _confirmingClose = false;
            }
        }));
    }
}
