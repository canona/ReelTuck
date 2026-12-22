using ReelTuck.Core;

namespace ReelTuck.Core.Tests;

public class DownloadTrackerTests
{
    private const string Dir = @"C:\Users\Lan Anh\Downloads\";

    [Fact]
    public void Full_Video_And_Audio_Merge_Sequence()
    {
        var t = new DownloadTracker();
        t.Feed("[youtube] Extracting URL: https://www.youtube.com/watch?v=dQw4w9WgXcQ");
        Assert.Equal(DownloadStage.FetchingInfo, t.Snapshot().Stage);
        Assert.Null(t.Snapshot().Percent);

        t.Feed("[info] dQw4w9WgXcQ: Downloading 1 format(s): 137+140");
        t.Feed($"[download] Destination: {Dir}Nghe mà thấm 😢 [dQw4w9WgXcQ].f137.mp4");
        var s = t.Snapshot();
        Assert.Equal(DownloadStage.Downloading, s.Stage);
        Assert.Equal("Nghe mà thấm 😢", s.Title);
        Assert.Equal(2, s.PartCount);
        Assert.Equal(0, s.PartIndex);

        t.Feed("[download]  50.0% of   20.00MiB at    2.00MiB/s ETA 00:05");
        Assert.Equal(25, t.Snapshot().Percent!.Value, 3);   // nửa phần 1 / 2 phần
        t.Feed("[download] 100% of   20.00MiB in 00:00:10 at 2.00MiB/s");
        Assert.Equal(50, t.Snapshot().Percent!.Value, 3);

        t.Feed($"[download] Destination: {Dir}Nghe mà thấm 😢 [dQw4w9WgXcQ].f140.m4a");
        t.Feed("[download]  50.0% of    2.00MiB at    1.00MiB/s ETA 00:01");
        s = t.Snapshot();
        Assert.Equal(1, s.PartIndex);
        Assert.Equal(75, s.Percent!.Value, 3);

        var final = $"{Dir}Nghe mà thấm 😢 [dQw4w9WgXcQ].mp4";
        t.Feed($"[Merger] Merging formats into \"{final}\"");
        Assert.Equal(DownloadStage.Merging, t.Snapshot().Stage);
        Assert.Null(t.Snapshot().Percent); // ghép: thanh vô định

        t.Feed($"Deleting original file {Dir}Nghe mà thấm 😢 [dQw4w9WgXcQ].f137.mp4 (pass -k to keep)");
        t.Feed($"Deleting original file {Dir}Nghe mà thấm 😢 [dQw4w9WgXcQ].f140.m4a (pass -k to keep)");

        Assert.Equal(final, t.FinalPath);
        Assert.Equal("dQw4w9WgXcQ", t.VideoId);
        t.MarkCompleted();
        Assert.Equal(100, t.Snapshot().Percent);
        Assert.Empty(t.Errors);
    }

    [Fact]
    public void Single_File_Download_Uses_Destination_As_Final()
    {
        var t = new DownloadTracker();
        t.Feed("[info] 7311234567890: Downloading 1 format(s): hd");
        var path = $"{Dir}634K views · 6.2K reactions ｜ Nghe mà thấm [7311234567890].mp4";
        t.Feed("[download] Destination: " + path);
        t.Feed("[download]  30.0% of 5.00MiB at 1.00MiB/s ETA 00:03");
        Assert.Equal(30, t.Snapshot().Percent!.Value, 3);
        Assert.Equal(path, t.FinalPath);
        Assert.Equal("634K views · 6.2K reactions ｜ Nghe mà thấm", t.Title);
    }

    [Fact]
    public void Audio_Extraction_Sets_Final_Path()
    {
        var t = new DownloadTracker();
        t.Feed("[info] abc: Downloading 1 format(s): 251");
        t.Feed($"[download] Destination: {Dir}Bài hát [abc].webm");
        t.Feed("[download] 100% of 3.00MiB in 00:00:02 at 1.50MiB/s");
        t.Feed($"[ExtractAudio] Destination: {Dir}Bài hát [abc].mp3");
        Assert.Equal(DownloadStage.ConvertingAudio, t.Stage);
        t.Feed($"Deleting original file {Dir}Bài hát [abc].webm (pass -k to keep)");
        Assert.Equal($"{Dir}Bài hát [abc].mp3", t.FinalPath);
    }

    [Fact]
    public void Already_Downloaded_Is_Complete()
    {
        var t = new DownloadTracker();
        t.Feed("[info] abc: Downloading 1 format(s): 137+140");
        t.Feed($"[download] {Dir}Video [abc].mp4 has already been downloaded");
        Assert.Equal($"{Dir}Video [abc].mp4", t.FinalPath);
        Assert.Equal(100, t.Snapshot().Percent);
    }

    [Fact]
    public void Collects_Errors_And_Warnings()
    {
        var t = new DownloadTracker();
        t.Feed("WARNING: [youtube] No supported JavaScript runtime could be found");
        t.Feed("ERROR: [youtube] abc: Requested format is not available");
        Assert.Single(t.Warnings);
        Assert.Single(t.Errors);
        Assert.Equal(ErrorKind.MissingJsRuntime, ErrorClassifier.Classify(t.Errors, t.Warnings));
    }

    [Fact]
    public void Extra_Destinations_Do_Not_Overflow_Parts()
    {
        var t = new DownloadTracker();
        t.Feed("[info] abc: Downloading 1 format(s): 18");
        t.Feed($"[download] Destination: {Dir}A [abc].mp4");
        t.Feed($"[download] Destination: {Dir}A [abc].mp4");
        Assert.Equal(0, t.Snapshot().PartIndex);
        Assert.InRange(t.Snapshot().Percent!.Value, 0, 100);
    }
}
