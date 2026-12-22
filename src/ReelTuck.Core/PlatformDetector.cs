using System.Text.RegularExpressions;

namespace ReelTuck.Core;

public sealed record UrlCheck(bool IsValid, string Url, VideoPlatform Platform)
{
    public static readonly UrlCheck Empty = new(false, "", VideoPlatform.Unknown);
}

/// <summary>
/// Nhận diện nền tảng từ link (hoặc cả đoạn văn bản chia sẻ có chứa link).
/// Cố tình không chặn link lạ: yt-dlp hỗ trợ hàng nghìn trang, chỉ cần là URL http(s) hợp lệ.
/// </summary>
public static class PlatformDetector
{
    private static readonly string[] YouTubeHosts = ["youtube.com", "youtu.be", "youtube-nocookie.com"];
    private static readonly string[] FacebookHosts = ["facebook.com", "fb.watch", "fb.com", "fb.gg"];
    private static readonly string[] TikTokHosts = ["tiktok.com"];

    // Ưu tiên URL có scheme; sau đó tới link "trần" của 3 nền tảng (vd người dùng gõ youtu.be/abc).
    private static readonly Regex UrlInText = new(
        @"https?://[^\s<>""'“”]+|(?<![\w.@/])(?:www\.|m\.|vt\.|vm\.|web\.)?(?:youtube\.com|youtu\.be|facebook\.com|fb\.watch|tiktok\.com)/[^\s<>""'“”]*",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly char[] TrailingJunk = ['.', ',', ';', '!', ')', ']', '}', '>', '"', '\'', '”', '’', '。', '，'];

    public static UrlCheck Analyze(string? input)
    {
        var text = input?.Trim() ?? "";
        if (text.Length == 0) return UrlCheck.Empty;

        var m = UrlInText.Match(text);
        var candidate = (m.Success ? m.Value : text).TrimEnd(TrailingJunk);
        if (!candidate.Contains("://", StringComparison.Ordinal))
        {
            if (candidate.Contains(' ') || !candidate.Contains('.')) return new UrlCheck(false, candidate, VideoPlatform.Unknown);
            candidate = "https://" + candidate;
        }

        if (!Uri.TryCreate(candidate, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            || !uri.Host.Contains('.'))
        {
            return new UrlCheck(false, candidate, VideoPlatform.Unknown);
        }

        return new UrlCheck(true, uri.AbsoluteUri, DetectHost(uri.Host));
    }

    public static VideoPlatform DetectHost(string host)
    {
        host = host.ToLowerInvariant().TrimEnd('.');
        if (Matches(host, YouTubeHosts)) return VideoPlatform.YouTube;
        if (Matches(host, FacebookHosts)) return VideoPlatform.Facebook;
        if (Matches(host, TikTokHosts)) return VideoPlatform.TikTok;
        return VideoPlatform.Unknown;
    }

    private static bool Matches(string host, string[] domains) =>
        domains.Any(d => host == d || host.EndsWith("." + d, StringComparison.Ordinal));
}
