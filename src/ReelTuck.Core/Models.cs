namespace ReelTuck.Core;

public enum VideoPlatform { Unknown, YouTube, Facebook, TikTok }

public enum VideoQuality { Best, P1080, P720, P480, AudioOnly }

public enum AppTheme { System, Light, Dark }

/// <summary>JS runtime mà yt-dlp hỗ trợ để giải mã YouTube, theo thứ tự ưu tiên.</summary>
public enum JsRuntime { None, Deno, Node, Bun, QuickJs }

public enum DownloadStage { Preparing, FetchingInfo, Downloading, Merging, ConvertingAudio, Finalizing, Completed }

public enum ErrorKind
{
    None,
    Unknown,
    ToolMissing,
    PrivateOrLogin,
    RateLimited,
    Network,
    OutdatedYtDlp,
    MissingFfmpeg,
    MissingJsRuntime,
    UnsupportedUrl,
    NotFound,
    GeoBlocked,
    DiskFull,
    PathTooLong,
}

public sealed record DownloadRequest(string Url, string OutputFolder, VideoQuality Quality);

/// <summary>Trạng thái tức thời của một lượt tải, dựng từ output của yt-dlp.</summary>
public sealed record DownloadSnapshot
{
    public DownloadStage Stage { get; init; }
    public string? Title { get; init; }

    /// <summary>Tiến độ tổng (0–100) gộp mọi phần hình/tiếng; null = chưa xác định.</summary>
    public double? Percent { get; init; }

    public long? DownloadedBytes { get; init; }
    public long? TotalBytes { get; init; }
    public double? SpeedBytesPerSecond { get; init; }
    public TimeSpan? Eta { get; init; }

    /// <summary>Phần đang tải (0-based) khi video tách hình & tiếng.</summary>
    public int PartIndex { get; init; }
    public int PartCount { get; init; } = 1;
}

public sealed record DownloadResult(
    bool Success,
    string? FilePath,
    long? FileSize,
    string? Title,
    ErrorKind Error,
    string? ErrorDetail,
    int ExitCode);

public static class QualityInfo
{
    public static IReadOnlyList<VideoQuality> All { get; } =
        [VideoQuality.Best, VideoQuality.P1080, VideoQuality.P720, VideoQuality.P480, VideoQuality.AudioOnly];

    public static string DisplayName(VideoQuality q) => q switch
    {
        VideoQuality.Best => "Tốt nhất (MP4)",
        VideoQuality.P1080 => "1080p Full HD (MP4)",
        VideoQuality.P720 => "720p HD (MP4)",
        VideoQuality.P480 => "480p Nhẹ máy (MP4)",
        VideoQuality.AudioOnly => "Chỉ âm thanh (MP3 / M4A)",
        _ => q.ToString(),
    };

    public static int? MaxHeight(VideoQuality q) => q switch
    {
        VideoQuality.P1080 => 1080,
        VideoQuality.P720 => 720,
        VideoQuality.P480 => 480,
        _ => null,
    };
}

public static class PlatformInfo
{
    public static string DisplayName(VideoPlatform p) => p switch
    {
        VideoPlatform.YouTube => "YouTube",
        VideoPlatform.Facebook => "Facebook",
        VideoPlatform.TikTok => "TikTok",
        _ => "Khác",
    };
}
