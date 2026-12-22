using System.Reflection;

namespace ReelTuck.App.Services;

/// <summary>Thông tin nhận diện dùng chung cho cửa sổ, trang Giới thiệu và hộp thoại.</summary>
public static class AppInfo
{
    public const string Name = "ReelTuck";
    public const string Tagline = "Tải video YouTube, Facebook & TikTok thành MP4";
    public const string RepoUrl = "https://github.com/canona/ReelTuck";

    /// <summary>Phiên bản dạng "1.0.0" (lấy từ &lt;Version&gt; trong csproj).</summary>
    public static string Version { get; } = FormatVersion(Assembly.GetExecutingAssembly().GetName().Version);

    private static string FormatVersion(Version? v) => v == null ? "?" : $"{v.Major}.{v.Minor}.{v.Build}";
}
