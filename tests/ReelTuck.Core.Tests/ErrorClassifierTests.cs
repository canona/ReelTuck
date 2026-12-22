using ReelTuck.Core;

namespace ReelTuck.Core.Tests;

public class ErrorClassifierTests
{
    [Theory]
    [InlineData("[youtube] abc: Private video. Sign in if you've been granted access to this video", ErrorKind.PrivateOrLogin)]
    [InlineData("[facebook] 123: This video is only available for registered users. Use --cookies-from-browser or --cookies for the authentication.", ErrorKind.PrivateOrLogin)]
    [InlineData("[youtube] abc: Sign in to confirm your age. This video may be inappropriate for some users.", ErrorKind.PrivateOrLogin)]
    [InlineData("[youtube] abc: Sign in to confirm you’re not a bot. Use --cookies-from-browser or --cookies", ErrorKind.RateLimited)]
    [InlineData("Unable to download webpage: HTTP Error 429: Too Many Requests", ErrorKind.RateLimited)]
    [InlineData("[TikTok] 123: Unable to download webpage: <urlopen error [Errno 11001] getaddrinfo failed> (caused by URLError)", ErrorKind.Network)]
    [InlineData("Unable to download video data: [WinError 10060] A connection attempt failed", ErrorKind.Network)]
    [InlineData("[youtube] abc: Read timed out.", ErrorKind.Network)]
    [InlineData("[youtube] abc: nsig extraction failed: Some formats may be missing", ErrorKind.OutdatedYtDlp)]
    [InlineData("[facebook] 123: Cannot parse data; please report this issue on https://github.com/yt-dlp/yt-dlp/issues", ErrorKind.OutdatedYtDlp)]
    [InlineData("unable to download video data: HTTP Error 403: Forbidden", ErrorKind.OutdatedYtDlp)]
    [InlineData("You have requested merging of multiple formats but ffmpeg is not installed. Aborting due to --abort-on-error", ErrorKind.MissingFfmpeg)]
    [InlineData("Postprocessing: ffprobe and ffmpeg not found. Please install or provide the path using --ffmpeg-location", ErrorKind.MissingFfmpeg)]
    [InlineData("[youtube] abc: Video unavailable. This video has been removed by the uploader", ErrorKind.NotFound)]
    [InlineData("[TikTok] 123: Unable to download webpage: HTTP Error 404: Not Found", ErrorKind.NotFound)]
    [InlineData("[generic] 'https://example.com/abc' is not a valid URL.", ErrorKind.UnsupportedUrl)]
    [InlineData("Unsupported URL: https://www.facebook.com/", ErrorKind.UnsupportedUrl)]
    [InlineData("[youtube] abc: The uploader has not made this video available in your country", ErrorKind.GeoBlocked)]
    [InlineData("unable to write data: [Errno 28] No space left on device", ErrorKind.DiskFull)]
    [InlineData("unable to open for writing: [Errno 36] File name too long", ErrorKind.PathTooLong)]
    [InlineData("Lỗi lạ chưa từng gặp 🤷", ErrorKind.Unknown)]
    public void Classifies_Error_Lines(string error, ErrorKind expected) =>
        Assert.Equal(expected, ErrorClassifier.Classify([error]));

    [Fact]
    public void Js_Runtime_Warning_Overrides_Generic_Format_Error()
    {
        var kind = ErrorClassifier.Classify(
            ["[youtube] abc: Requested format is not available. Use --list-formats for a list of available formats"],
            ["[youtube] No supported JavaScript runtime could be found. YouTube extraction without a JS runtime has been deprecated"]);
        Assert.Equal(ErrorKind.MissingJsRuntime, kind);
    }

    [Fact]
    public void Js_Warning_Does_Not_Hide_Specific_Error()
    {
        var kind = ErrorClassifier.Classify(
            ["[youtube] abc: Private video. Sign in if you've been granted access"],
            ["n challenge solving failed: Some formats may be missing"]);
        Assert.Equal(ErrorKind.PrivateOrLogin, kind);
    }

    [Fact]
    public void No_Errors_Is_Unknown() => Assert.Equal(ErrorKind.Unknown, ErrorClassifier.Classify([]));

    [Fact]
    public void Every_Kind_Has_Vietnamese_Advice()
    {
        foreach (var kind in Enum.GetValues<ErrorKind>())
        {
            var a = ErrorCatalog.Describe(kind);
            Assert.False(string.IsNullOrWhiteSpace(a.Title));
            Assert.False(string.IsNullOrWhiteSpace(a.Message));
            Assert.False(string.IsNullOrWhiteSpace(a.GuideAnchor));
        }
        Assert.True(ErrorCatalog.Describe(ErrorKind.OutdatedYtDlp).SuggestUpdate);
        Assert.Equal("faq-facebook", ErrorCatalog.Describe(ErrorKind.PrivateOrLogin, VideoPlatform.Facebook).GuideAnchor);
    }
}
