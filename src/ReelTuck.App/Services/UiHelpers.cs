using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using Ui = Wpf.Ui.Controls;

namespace ReelTuck.App
{
    public static class AppCommands
    {
        /// <summary>Mở màn Hướng dẫn; CommandParameter = mã mục (vd "quality", "faq-log", "getlink-tiktok").</summary>
        public static readonly RoutedUICommand OpenHelp = new("Mở hướng dẫn", nameof(OpenHelp), typeof(AppCommands));
    }
}

namespace ReelTuck.App.Services
{
    public static class Dialogs
    {
        public static async Task<bool> ConfirmAsync(string title, string message, string primaryText, string closeText)
        {
            var box = Create(title, message, closeText);
            box.PrimaryButtonText = primaryText;
            box.PrimaryButtonAppearance = Ui.ControlAppearance.Primary;
            return await box.ShowDialogAsync() == Ui.MessageBoxResult.Primary;
        }

        public static async Task InfoAsync(string title, string message)
        {
            var box = Create(title, message, "Đóng");
            box.IsPrimaryButtonEnabled = false;
            await box.ShowDialogAsync();
        }

        private static Ui.MessageBox Create(string title, string message, string closeText)
        {
            var box = new Ui.MessageBox
            {
                Title = title,
                Content = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap, MaxWidth = 440, FontSize = 14 },
                CloseButtonText = closeText,
                IsSecondaryButtonEnabled = false,
                SecondaryButtonText = "",
                Owner = Application.Current.MainWindow is { IsVisible: true } w ? w : null,
            };
#pragma warning disable CS0618 // Close() đóng hộp thoại với kết quả None — đúng ý nghĩa của phím Esc
            box.PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) box.Close(); };
#pragma warning restore CS0618
            return box;
        }
    }

    public static class Shell
    {
        public static bool OpenFile(string path) => Start(new ProcessStartInfo(path) { UseShellExecute = true });

        /// <summary>Mở thư mục; nếu có file thì bôi chọn sẵn file đó trong Explorer.</summary>
        public static bool OpenFolder(string folder, string? selectFile = null)
        {
            if (selectFile != null && File.Exists(selectFile))
                return Start(new ProcessStartInfo("explorer.exe", $"/select,\"{selectFile}\"") { UseShellExecute = true });
            if (!Directory.Exists(folder)) return false;
            return Start(new ProcessStartInfo(folder) { UseShellExecute = true });
        }

        public static bool OpenUrl(string url) => Start(new ProcessStartInfo(url) { UseShellExecute = true });

        private static bool Start(ProcessStartInfo psi)
        {
            try
            {
                Process.Start(psi)?.Dispose();
                return true;
            }
            catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or FileNotFoundException)
            {
                return false;
            }
        }

        public static string? GetClipboardText()
        {
            for (var i = 0; i < 4; i++)
            {
                try { return Clipboard.ContainsText() ? Clipboard.GetText() : ""; }
                catch (COMException) { Thread.Sleep(60); } // clipboard đang bị app khác giữ
            }
            return null;
        }

        public static bool SetClipboardText(string text)
        {
            for (var i = 0; i < 4; i++)
            {
                try { Clipboard.SetText(text); return true; }
                catch (COMException) { Thread.Sleep(60); }
            }
            return false;
        }
    }

    public static class Anim
    {
        public static void FadeIn(UIElement el, int ms = 180)
        {
            el.BeginAnimation(UIElement.OpacityProperty,
                new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(ms)) { EasingFunction = new QuadraticEase() });
        }

        /// <summary>Nháy nhẹ để chỉ cho người dùng mục vừa được mở.</summary>
        public static void Flash(UIElement el)
        {
            var a = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(1100) };
            a.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            a.KeyFrames.Add(new LinearDoubleKeyFrame(0.35, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(220))));
            a.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(500))));
            a.KeyFrames.Add(new LinearDoubleKeyFrame(0.55, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(720))));
            a.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(1100))));
            el.BeginAnimation(UIElement.OpacityProperty, a);
        }
    }

    /// <summary>Mục chất lượng cho ComboBox (hiển thị tên tiếng Việt).</summary>
    public sealed record QualityItem(Core.VideoQuality Value)
    {
        public override string ToString() => Core.QualityInfo.DisplayName(Value);
    }
}
