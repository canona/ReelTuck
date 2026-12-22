using ReelTuck.Core;

namespace ReelTuck.Core.Tests;

public class YtDlpOutputParserTests
{
    private const string VnPath = @"C:\Users\Lan Anh\Downloads\634K views · 6.2K reactions ｜ Nghe mà thấm 😢 lời mẹ dặn [1234567890].mp4";

    [Fact]
    public void Progress_Line_With_Speed_And_Eta()
    {
        var l = YtDlpOutputParser.ParseLine("[download]  45.3% of   10.00MiB at    2.00MiB/s ETA 00:05");
        Assert.Equal(YtDlpLineKind.Progress, l.Kind);
        Assert.Equal(45.3, l.Percent!.Value, 3);
        Assert.Equal(10L * 1024 * 1024, l.TotalBytes);
        Assert.Equal(2d * 1024 * 1024, l.SpeedBytesPerSecond);
        Assert.Equal(TimeSpan.FromSeconds(5), l.Eta);
        Assert.False(l.IsFinished);
        Assert.False(l.IsEstimate);
        Assert.Equal((long)(10L * 1024 * 1024 * 0.453), l.DownloadedBytes);
    }

    [Fact]
    public void Progress_Line_Estimated_Total_With_Fragments()
    {
        var l = YtDlpOutputParser.ParseLine("[download]  12.0% of ~  85.50MiB at    3.10MiB/s ETA 00:24 (frag 3/25)");
        Assert.Equal(YtDlpLineKind.Progress, l.Kind);
        Assert.Equal(12.0, l.Percent);
        Assert.True(l.IsEstimate);
        Assert.Equal((long)Math.Round(85.5 * 1024 * 1024), l.TotalBytes);
        Assert.Equal(TimeSpan.FromSeconds(24), l.Eta);
    }

    [Fact]
    public void Progress_Line_Unknown_Speed_And_Eta()
    {
        var l = YtDlpOutputParser.ParseLine("[download]   0.0% of    4.21MiB at  Unknown B/s ETA Unknown");
        Assert.Equal(YtDlpLineKind.Progress, l.Kind);
        Assert.Equal(0, l.Percent);
        Assert.Null(l.SpeedBytesPerSecond);
        Assert.Null(l.Eta);
    }

    [Fact]
    public void Progress_Line_Completed()
    {
        var l = YtDlpOutputParser.ParseLine("[download] 100% of   10.00MiB in 00:00:05 at 2.00MiB/s");
        Assert.Equal(YtDlpLineKind.Progress, l.Kind);
        Assert.Equal(100, l.Percent);
        Assert.True(l.IsFinished);
        Assert.Equal(2d * 1024 * 1024, l.SpeedBytesPerSecond);
    }

    [Fact]
    public void Progress_Line_Without_Total()
    {
        var l = YtDlpOutputParser.ParseLine("[download]    1.50MiB at  500.00KiB/s (00:00:02)");
        Assert.Equal(YtDlpLineKind.Progress, l.Kind);
        Assert.Null(l.Percent);
        Assert.Equal((long)(1.5 * 1024 * 1024), l.DownloadedBytes);
        Assert.Equal(500d * 1024, l.SpeedBytesPerSecond);
    }

    [Fact]
    public void Progress_Line_With_Ansi_Colors_And_CR()
    {
        var l = YtDlpOutputParser.ParseLine("\u001b[0;94m[download]\u001b[0m  50.0% of 2.00MiB at 1.00MiB/s ETA 00:01\r");
        Assert.Equal(YtDlpLineKind.Progress, l.Kind);
        Assert.Equal(50, l.Percent);
    }

    [Fact]
    public void Destination_With_Vietnamese_Emoji_And_Spaces()
    {
        var path = @"D:\Video tải về\634K views · 6.2K reactions ｜ Nghe mà thấm 😢 [1234567890].f137.mp4";
        var l = YtDlpOutputParser.ParseLine("[download] Destination: " + path);
        Assert.Equal(YtDlpLineKind.Destination, l.Kind);
        Assert.Equal(path, l.Path);
    }

    [Fact]
    public void Merger_Line()
    {
        var l = YtDlpOutputParser.ParseLine($"[Merger] Merging formats into \"{VnPath}\"");
        Assert.Equal(YtDlpLineKind.Merging, l.Kind);
        Assert.Equal(VnPath, l.Path);
    }

    [Fact]
    public void Deleting_Original_File_Line()
    {
        var p = @"C:\Users\Lan Anh\Downloads\Nghe mà thấm 😢 [abc_DEF-123].f251.webm";
        var l = YtDlpOutputParser.ParseLine($"Deleting original file {p} (pass -k to keep)");
        Assert.Equal(YtDlpLineKind.DeletingOriginal, l.Kind);
        Assert.Equal(p, l.Path);
    }

    [Fact]
    public void Already_Downloaded_Line()
    {
        var l = YtDlpOutputParser.ParseLine($"[download] {VnPath} has already been downloaded");
        Assert.Equal(YtDlpLineKind.AlreadyDownloaded, l.Kind);
        Assert.Equal(VnPath, l.Path);

        var merged = YtDlpOutputParser.ParseLine($"[download] {VnPath} has already been downloaded and merged");
        Assert.Equal(YtDlpLineKind.AlreadyDownloaded, merged.Kind);
        Assert.Equal(VnPath, merged.Path);
    }

    [Fact]
    public void ExtractAudio_Lines()
    {
        var l = YtDlpOutputParser.ParseLine(@"[ExtractAudio] Destination: C:\Nhạc\Bài hát hay [xyz].mp3");
        Assert.Equal(YtDlpLineKind.ExtractAudio, l.Kind);
        Assert.Equal(@"C:\Nhạc\Bài hát hay [xyz].mp3", l.Path);

        var skip = YtDlpOutputParser.ParseLine(@"[ExtractAudio] Not converting audio C:\Nhạc\a [x].mp3; file is already in target format mp3");
        Assert.Equal(YtDlpLineKind.ExtractAudio, skip.Kind);
        Assert.Equal(@"C:\Nhạc\a [x].mp3", skip.Path);
    }

    [Fact]
    public void Formats_Selected_Line_Counts_Parts()
    {
        var two = YtDlpOutputParser.ParseLine("[info] dQw4w9WgXcQ: Downloading 1 format(s): 137+140");
        Assert.Equal(YtDlpLineKind.FormatsSelected, two.Kind);
        Assert.Equal("dQw4w9WgXcQ", two.VideoId);
        Assert.Equal(2, two.FormatCount);

        var one = YtDlpOutputParser.ParseLine("[info] 7311234567890: Downloading 1 format(s): hd");
        Assert.Equal(1, one.FormatCount);
    }

    [Fact]
    public void Error_Line_With_Vietnamese_And_Emoji()
    {
        var l = YtDlpOutputParser.ParseLine("ERROR: [facebook] 1234567890: Không thể tải 😢 \"634K views · 6.2K reactions | Nghe mà thấm...\"");
        Assert.Equal(YtDlpLineKind.Error, l.Kind);
        Assert.StartsWith("[facebook] 1234567890: Không thể tải 😢", l.Message);
    }

    [Fact]
    public void Warning_And_Extractor_And_Other_Lines()
    {
        Assert.Equal(YtDlpLineKind.Warning, YtDlpOutputParser.ParseLine("WARNING: [youtube] No supported JavaScript runtime could be found").Kind);

        var ex = YtDlpOutputParser.ParseLine("[youtube] dQw4w9WgXcQ: Downloading webpage");
        Assert.Equal(YtDlpLineKind.Extracting, ex.Kind);
        Assert.Equal("dQw4w9WgXcQ", ex.VideoId);

        var url = YtDlpOutputParser.ParseLine("[youtube] Extracting URL: https://youtu.be/dQw4w9WgXcQ");
        Assert.Equal(YtDlpLineKind.Extracting, url.Kind);
        Assert.Null(url.VideoId);

        Assert.Equal(YtDlpLineKind.Fixup, YtDlpOutputParser.ParseLine("[FixupM3u8] Fixing MPEG-TS in MP4 container of \"a.mp4\"").Kind);
        Assert.Equal(YtDlpLineKind.Other, YtDlpOutputParser.ParseLine("random text").Kind);
        Assert.Equal(YtDlpLineKind.Other, YtDlpOutputParser.ParseLine("").Kind);
    }

    [Theory]
    [InlineData("10.00MiB", 10L * 1024 * 1024)]
    [InlineData("512KiB", 512L * 1024)]
    [InlineData("1.5GiB", 1610612736L)]
    [InlineData("2.5MB", 2500000L)]
    [InlineData("100B", 100L)]
    public void ParseSize(string input, long expected) => Assert.Equal(expected, YtDlpOutputParser.ParseSize(input));

    [Theory]
    [InlineData("00:05", 5)]
    [InlineData("01:02:03", 3723)]
    [InlineData("1:00:00:00", 86400)]
    public void ParseDuration(string input, int seconds) =>
        Assert.Equal(TimeSpan.FromSeconds(seconds), YtDlpOutputParser.ParseDuration(input));
}
