using ReelTuck.Core;

namespace ReelTuck.Core.Tests;

public class PlatformDetectorTests
{
    [Theory]
    [InlineData("https://www.youtube.com/watch?v=dQw4w9WgXcQ", VideoPlatform.YouTube)]
    [InlineData("https://youtu.be/dQw4w9WgXcQ?si=abc", VideoPlatform.YouTube)]
    [InlineData("https://m.youtube.com/shorts/abc123", VideoPlatform.YouTube)]
    [InlineData("https://music.youtube.com/watch?v=abc", VideoPlatform.YouTube)]
    [InlineData("https://www.facebook.com/share/v/1AbCdEfGh/", VideoPlatform.Facebook)]
    [InlineData("https://www.facebook.com/reel/1234567890", VideoPlatform.Facebook)]
    [InlineData("https://fb.watch/abcDEF/", VideoPlatform.Facebook)]
    [InlineData("https://web.facebook.com/watch/?v=123", VideoPlatform.Facebook)]
    [InlineData("https://www.tiktok.com/@user.name/video/7311234567890123456", VideoPlatform.TikTok)]
    [InlineData("https://vt.tiktok.com/ZSabc123/", VideoPlatform.TikTok)]
    [InlineData("https://vm.tiktok.com/ZMabc/", VideoPlatform.TikTok)]
    [InlineData("https://vimeo.com/123456", VideoPlatform.Unknown)]
    public void Detects_Platform(string url, VideoPlatform expected)
    {
        var r = PlatformDetector.Analyze(url);
        Assert.True(r.IsValid);
        Assert.Equal(expected, r.Platform);
    }

    [Fact]
    public void Extracts_Url_From_Share_Text()
    {
        var r = PlatformDetector.Analyze("Xem video hay của @abc trên TikTok! 😍 https://vt.tiktok.com/ZSabc123/ Tải TikTok ngay.");
        Assert.True(r.IsValid);
        Assert.Equal(VideoPlatform.TikTok, r.Platform);
        Assert.Equal("https://vt.tiktok.com/ZSabc123/", r.Url);
    }

    [Theory]
    [InlineData("youtu.be/dQw4w9WgXcQ", "https://youtu.be/dQw4w9WgXcQ")]
    [InlineData("www.facebook.com/reel/123", "https://www.facebook.com/reel/123")]
    [InlineData("  https://youtu.be/abc).  ", "https://youtu.be/abc")]
    public void Normalizes_Bare_Links(string input, string expected)
    {
        var r = PlatformDetector.Analyze(input);
        Assert.True(r.IsValid);
        Assert.Equal(expected, r.Url);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("xin chào")]
    [InlineData("ftp://example.com/a.mp4")]
    [InlineData("localhost")]
    public void Rejects_Invalid(string input) => Assert.False(PlatformDetector.Analyze(input).IsValid);
}

public class YtDlpArgsBuilderTests
{
    private const string Folder = @"C:\Users\Lan Anh\Downloads";
    private const string Url = "https://youtu.be/abc";

    private static string? After(List<string> args, string flag)
    {
        var i = args.IndexOf(flag);
        return i >= 0 && i + 1 < args.Count ? args[i + 1] : null;
    }

    [Fact]
    public void Best_Quality_With_Ffmpeg_Merges_To_Mp4()
    {
        var a = YtDlpArgsBuilder.Build(new DownloadRequest(Url, Folder, VideoQuality.Best), @"C:\ff\ffmpeg.exe", [JsRuntime.Deno]);
        Assert.Equal("res,ext:mp4:m4a", After(a, "-S"));
        Assert.Equal("bv*+ba/b", After(a, "-f"));
        Assert.Equal("mp4", After(a, "--merge-output-format"));
        Assert.Equal(@"C:\ff\ffmpeg.exe", After(a, "--ffmpeg-location"));
        Assert.Equal(Folder, After(a, "-P"));
        Assert.DoesNotContain("--js-runtimes", a);
        Assert.Contains("--no-playlist", a);
        Assert.Equal(["--", Url], a.TakeLast(2));
        Assert.Equal("%(title).150B [%(id)s].%(ext)s", After(a, "-o"));
    }

    [Theory]
    [InlineData(VideoQuality.P1080, "res:1080,ext:mp4:m4a")]
    [InlineData(VideoQuality.P720, "res:720,ext:mp4:m4a")]
    [InlineData(VideoQuality.P480, "res:480,ext:mp4:m4a")]
    public void Height_Limits(VideoQuality q, string sort) =>
        Assert.Equal(sort, After(YtDlpArgsBuilder.Build(new DownloadRequest(Url, Folder, q), "ffmpeg.exe", []), "-S"));

    [Fact]
    public void Node_Runtime_Flag_When_No_Deno()
    {
        var a = YtDlpArgsBuilder.Build(new DownloadRequest(Url, Folder, VideoQuality.Best), null, [JsRuntime.Node]);
        Assert.Equal("node", After(a, "--js-runtimes"));
    }

    [Fact]
    public void All_Available_Runtimes_Are_Enabled_Deno_Needs_No_Flag()
    {
        var a = YtDlpArgsBuilder.Build(new DownloadRequest(Url, Folder, VideoQuality.Best), null,
            [JsRuntime.Deno, JsRuntime.Node, JsRuntime.Bun, JsRuntime.QuickJs]);
        var flags = a.Select((x, i) => (x, i)).Where(t => t.x == "--js-runtimes").Select(t => a[t.i + 1]).ToList();
        Assert.Equal(["node", "bun", "quickjs"], flags);
    }

    [Theory]
    [InlineData(JsRuntime.Bun, "bun")]
    [InlineData(JsRuntime.QuickJs, "quickjs")]
    public void Single_Runtime_Flag(JsRuntime rt, string flag) =>
        Assert.Equal(flag, After(YtDlpArgsBuilder.Build(new DownloadRequest(Url, Folder, VideoQuality.Best), null, [rt]), "--js-runtimes"));

    [Fact]
    public void Audio_Without_Ffprobe_Keeps_M4a()
    {
        var a = YtDlpArgsBuilder.Build(new DownloadRequest(Url, Folder, VideoQuality.AudioOnly), "ffmpeg.exe", [], hasFfprobe: false);
        Assert.DoesNotContain("-x", a);
        Assert.Equal("ba[ext=m4a]/ba/b", After(a, "-f"));
    }

    [Fact]
    public void Without_Ffmpeg_Uses_Single_File_Formats()
    {
        var v = YtDlpArgsBuilder.Build(new DownloadRequest(Url, Folder, VideoQuality.P720), null, []);
        Assert.Equal("b", After(v, "-f"));
        Assert.DoesNotContain("--merge-output-format", v);
        Assert.DoesNotContain("--ffmpeg-location", v);

        var audio = YtDlpArgsBuilder.Build(new DownloadRequest(Url, Folder, VideoQuality.AudioOnly), null, []);
        Assert.Equal("ba[ext=m4a]/ba/b", After(audio, "-f"));
        Assert.DoesNotContain("-x", audio);
    }

    [Fact]
    public void Audio_With_Ffmpeg_Converts_To_Mp3()
    {
        var a = YtDlpArgsBuilder.Build(new DownloadRequest(Url, Folder, VideoQuality.AudioOnly), "ffmpeg.exe", []);
        Assert.Contains("-x", a);
        Assert.Equal("mp3", After(a, "--audio-format"));
    }

    [Fact]
    public void Url_Starting_With_Dash_Is_Not_Treated_As_Option()
    {
        var a = YtDlpArgsBuilder.Build(new DownloadRequest("-U", Folder, VideoQuality.Best), null, []);
        Assert.Equal("--", a[^2]);
    }
}
