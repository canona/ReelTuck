namespace ReelTuck.Core;

/// <summary>Phân loại lỗi yt-dlp (theo các dòng ERROR/WARNING) thành nhóm lỗi dễ hiểu.</summary>
public static class ErrorClassifier
{
    // Thứ tự quan trọng: nhóm cụ thể đứng trước, "cần cập nhật" luôn ở cuối vì nó là lỗi chung chung nhất.
    private static readonly (ErrorKind Kind, string[] Needles)[] Rules =
    [
        (ErrorKind.DiskFull, ["No space left on device", "WinError 112", "Errno 28", "disk is full"]),
        (ErrorKind.PathTooLong, ["File name too long", "WinError 206", "Errno 36", "path too long"]),
        (ErrorKind.MissingFfmpeg, ["ffmpeg is not installed", "ffmpeg not found", "ffprobe and ffmpeg not found", "ffmpeg-location", "ffprobe not found"]),
        (ErrorKind.RateLimited, ["not a bot", "HTTP Error 429", "Too Many Requests", "rate-limit", "rate limit"]),
        (ErrorKind.PrivateOrLogin, [
            "Private video", "video is private", "is private", "Sign in to confirm your age", "age-restricted", "age restricted",
            "login required", "log in", "logged-in", "logged in", "registered users", "requires authentication",
            "--cookies", "members-only", "members only", "only available for", "Join this channel"]),
        (ErrorKind.GeoBlocked, ["available in your country", "geo restriction", "geo-restricted", "geo restricted", "available in your location"]),
        (ErrorKind.NotFound, ["Video unavailable", "HTTP Error 404", "has been removed", "no longer available", "does not exist", "This video is unavailable", "content isn't available", "content is not available"]),
        (ErrorKind.UnsupportedUrl, ["Unsupported URL", "is not a valid URL", "not a valid URL"]),
        (ErrorKind.Network, [
            "urlopen error", "getaddrinfo", "Failed to resolve", "name resolution", "Connection refused", "Connection reset",
            "Connection aborted", "timed out", "Network is unreachable", "No route to host", "Remote end closed",
            "RemoteDisconnected", "IncompleteRead", "Max retries exceeded", "Giving up after",
            "WinError 10051", "WinError 10053", "WinError 10054", "WinError 10060", "WinError 10061", "WinError 11001", "WinError 11004"]),
        (ErrorKind.MissingJsRuntime, JsNeedles),
        (ErrorKind.OutdatedYtDlp, [
            "Unable to extract", "nsig extraction failed", "Signature extraction failed", "please report this issue",
            "Cannot parse data", "HTTP Error 403", "Requested format is not available", "Unable to download API",
            "Failed to parse JSON", "No video formats found", "Only images are available"]),
    ];

    private static string[] JsNeedles => ["JavaScript runtime", "JS runtime", "js-runtimes", "n challenge", "challenge solv", "yt-dlp-ejs"];

    public static ErrorKind Classify(IEnumerable<string> errors, IEnumerable<string>? warnings = null)
    {
        var errs = errors.ToList();
        var warns = warnings?.ToList() ?? [];

        foreach (var (kind, needles) in Rules)
        {
            // Lỗi chung chung (vd "Requested format is not available") mà kèm cảnh báo thiếu JS runtime
            // thì nguyên nhân thật là thiếu Node/Deno, không phải yt-dlp cũ.
            if (kind == ErrorKind.OutdatedYtDlp && ContainsAny(warns, JsNeedles)) return ErrorKind.MissingJsRuntime;
            if (ContainsAny(errs, needles)) return kind;
        }
        return ErrorKind.Unknown;
    }

    private static bool ContainsAny(List<string> lines, string[] needles) =>
        lines.Any(l => needles.Any(n => l.Contains(n, StringComparison.OrdinalIgnoreCase)));
}

/// <summary>Lời giải thích tiếng Việt và hành động gợi ý cho từng nhóm lỗi.</summary>
public sealed record ErrorAdvice(string Title, string Message, bool SuggestUpdate, string GuideAnchor);

public static class ErrorCatalog
{
    public static ErrorAdvice Describe(ErrorKind kind, VideoPlatform platform = VideoPlatform.Unknown) => kind switch
    {
        ErrorKind.PrivateOrLogin => new(
            "Video riêng tư hoặc cần đăng nhập",
            "Video này đang để chế độ Riêng tư, Bạn bè, nhóm kín hoặc giới hạn độ tuổi nên không tải được. " +
            "ReelTuck chỉ tải được video Công khai — hãy kiểm tra lại quyền xem của video.",
            false, platform == VideoPlatform.Facebook ? "faq-facebook" : "faq-private"),
        ErrorKind.RateLimited => new(
            "Nền tảng tạm thời chặn lượt tải",
            "Trang video đang yêu cầu xác minh \"không phải robot\" hoặc giới hạn số lượt tải. " +
            "Hãy đợi vài phút, thử đổi mạng (ví dụ phát Wi-Fi từ điện thoại) rồi tải lại.",
            true, "faq-network"),
        ErrorKind.Network => new(
            "Không kết nối được mạng",
            "Mạng đang chập chờn hoặc bị ngắt. Hãy kiểm tra Wi-Fi / cáp mạng rồi bấm Thử lại.",
            false, "faq-network"),
        ErrorKind.OutdatedYtDlp => new(
            "Công cụ tải cần được cập nhật",
            "Trang video vừa thay đổi cách hoạt động nên công cụ tải (yt-dlp) cần bản mới. " +
            "Bấm \"Cập nhật yt-dlp\" rồi thử lại — thường chỉ mất vài giây.",
            true, "faq-outdated"),
        ErrorKind.MissingFfmpeg => new(
            "Thiếu công cụ ghép hình & tiếng (ffmpeg)",
            "Không có ffmpeg nên không ghép được video chất lượng cao thành MP4. " +
            "Hãy xem mục Kiểm tra hệ thống để cài ffmpeg, hoặc chọn chất lượng thấp hơn.",
            false, "faq-noaudio"),
        ErrorKind.MissingJsRuntime => new(
            "YouTube cần JS runtime (Node.js) để tải",
            "YouTube hiện yêu cầu máy có một JS runtime: Node.js 22+, Deno 2.3+, Bun 1.2.11+ hoặc QuickJS. " +
            "Cách dễ nhất: cài Node.js bản LTS miễn phí từ nodejs.org, rồi mở lại ReelTuck.",
            false, "faq-jsruntime"),
        ErrorKind.UnsupportedUrl => new(
            "Đường dẫn chưa đúng hoặc không được hỗ trợ",
            "Hãy sao chép đúng link của bài video (từ nút Chia sẻ → Sao chép liên kết), " +
            "không dùng link trang chủ hay trang cá nhân.",
            false, platform switch
            {
                VideoPlatform.YouTube => "getlink-youtube",
                VideoPlatform.Facebook => "getlink-facebook",
                VideoPlatform.TikTok => "getlink-tiktok",
                _ => "getlink",
            }),
        ErrorKind.NotFound => new(
            "Không tìm thấy video",
            "Video có thể đã bị xóa, bị ẩn, hoặc đường dẫn bị thiếu ký tự. Hãy mở link trên trình duyệt để kiểm tra.",
            false, "getlink"),
        ErrorKind.GeoBlocked => new(
            "Video bị chặn theo khu vực",
            "Chủ video không cho phép xem video này tại Việt Nam nên không tải được.",
            false, "faq-private"),
        ErrorKind.DiskFull => new(
            "Ổ đĩa đã đầy",
            "Không còn đủ chỗ trống để lưu video. Hãy xóa bớt file hoặc chọn thư mục lưu ở ổ đĩa khác.",
            false, "faq-folder-cancel"),
        ErrorKind.PathTooLong => new(
            "Đường dẫn lưu quá dài",
            "Thư mục lưu nằm quá sâu nên Windows không tạo được file. Hãy chọn thư mục ngắn hơn, ví dụ D:\\Video.",
            false, "faq-filename"),
        ErrorKind.ToolMissing => new(
            "Chưa tải được công cụ yt-dlp",
            "ReelTuck cần tải công cụ yt-dlp ở lần dùng đầu tiên nhưng chưa tải được. Hãy kiểm tra mạng rồi thử lại.",
            true, "health"),
        _ => new(
            "Tải không thành công",
            "Đã xảy ra lỗi chưa rõ nguyên nhân. Hãy thử \"Cập nhật yt-dlp\" rồi tải lại. Nếu vẫn lỗi, " +
            "mở \"Nhật ký kỹ thuật\" bên dưới, bấm Sao chép log và gửi cho người hỗ trợ.",
            true, "faq-outdated"),
    };
}
