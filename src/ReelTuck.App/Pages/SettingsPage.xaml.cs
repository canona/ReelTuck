using System.Windows;
using System.Windows.Controls;
using ReelTuck.App.Services;
using ReelTuck.Core;
using Microsoft.Win32;

namespace ReelTuck.App.Pages;

public partial class SettingsPage : UserControl
{
    private readonly AppHost _host;
    private readonly Window _window;
    private bool _loading;

    public SettingsPage(AppHost host, Window window)
    {
        _host = host;
        _window = window;
        InitializeComponent();

        QualityBox.ItemsSource = QualityInfo.All.Select(q => new QualityItem(q)).ToList();
        AboutLogo.Source = BrandAssets.Logo;
        AboutTitle.Text = $"{AppInfo.Name} {AppInfo.Version}";
        DataDirText.Text = "Cài đặt & lịch sử được lưu tại: " + SettingsStore.DefaultDir;
        HealthPanel.Attach(host);
        Load();
    }

    public void OnShown() => Load();

    private AppSettings Current => _host.Settings.Current;

    private void Load()
    {
        _loading = true;
        FolderText.Text = Current.ResolveDownloadFolder();
        ResetFolderButton.IsEnabled = Current.DownloadFolder != null;
        QualityBox.SelectedIndex = Math.Max(0, QualityInfo.All.ToList().IndexOf(Current.DefaultQuality));
        (Current.Theme switch
        {
            AppTheme.Light => ThemeLight,
            AppTheme.Dark => ThemeDark,
            _ => ThemeSystem,
        }).IsChecked = true;
        _loading = false;
    }

    private void ChooseFolder_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFolderDialog { Title = "Chọn thư mục lưu video mặc định", InitialDirectory = Current.ResolveDownloadFolder() };
        if (dlg.ShowDialog(_window) != true) return;
        Current.DownloadFolder = string.Equals(dlg.FolderName, KnownFolders.Downloads, StringComparison.OrdinalIgnoreCase) ? null : dlg.FolderName;
        _host.SaveSettings();
        Load();
    }

    private void ResetFolder_Click(object sender, RoutedEventArgs e)
    {
        Current.DownloadFolder = null; // luôn lấy động thư mục Downloads của user hiện tại
        _host.SaveSettings();
        Load();
    }

    private void OpenFolder_Click(object sender, RoutedEventArgs e) => Shell.OpenFolder(Current.ResolveDownloadFolder());

    private void QualityBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || QualityBox.SelectedItem is not QualityItem q) return;
        Current.DefaultQuality = q.Value;
        _host.SaveSettings();
    }

    private void Theme_Checked(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        var theme = sender == ThemeLight ? AppTheme.Light : sender == ThemeDark ? AppTheme.Dark : AppTheme.System;
        Current.Theme = theme;
        _host.SaveSettings();
        _host.ApplyTheme(theme, _window);
    }

    private void Guide_Click(object sender, RoutedEventArgs e) => _host.Navigate(PageKey.Guide);

    private void ResetWelcome_Click(object sender, RoutedEventArgs e)
    {
        Current.HasSeenWelcome = false;
        _host.SaveSettings();
        _host.Navigate(PageKey.Download);
    }

    private void Repo_Click(object sender, RoutedEventArgs e) => Shell.OpenUrl(AppInfo.RepoUrl);

    private void OpenDataDir_Click(object sender, RoutedEventArgs e)
    {
        Directory.CreateDirectory(SettingsStore.DefaultDir);
        Shell.OpenFolder(SettingsStore.DefaultDir);
    }
}
