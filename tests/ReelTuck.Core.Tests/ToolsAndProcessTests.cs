using System.Diagnostics;
using ReelTuck.Core;

namespace ReelTuck.Core.Tests;

public class ToolHealthTests
{
    private static readonly DateOnly Today = new(2026, 12, 22);

    [Fact]
    public void YtDlp_Fresh_Is_Ok() =>
        Assert.Equal(HealthLevel.Ok, ToolHealthService.EvaluateYtDlp(@"C:\yt-dlp.exe", "2026.12.01", Today).Level);

    [Fact]
    public void YtDlp_Old_Is_Warning()
    {
        var h = ToolHealthService.EvaluateYtDlp(@"C:\yt-dlp.exe", "2026.06.01", Today);
        Assert.Equal(HealthLevel.Warning, h.Level);
        Assert.Contains("cũ", h.Status);
    }

    [Fact]
    public void YtDlp_Missing_Will_Be_Auto_Downloaded() =>
        Assert.Equal(HealthLevel.Warning, ToolHealthService.EvaluateYtDlp(null, null, Today).Level);

    [Fact]
    public void YtDlp_Broken_Is_Red() =>
        Assert.Equal(HealthLevel.Missing, ToolHealthService.EvaluateYtDlp(@"C:\yt-dlp.exe", null, Today).Level);

    private const string FfLine = "ffmpeg version 7.1-full_build-www.gyan.dev Copyright (c) 2000-2024";
    private const string ProbeLine = "ffprobe version 7.1-full_build-www.gyan.dev Copyright (c) 2007-2024";

    [Fact]
    public void Ffmpeg()
    {
        var ok = ToolHealthService.EvaluateFfmpeg(@"C:\ff\ffmpeg.exe", FfLine, @"C:\ff\ffprobe.exe", ProbeLine);
        Assert.Equal(HealthLevel.Ok, ok.Level);
        Assert.Equal("7.1", ok.Version);
        Assert.Equal(HealthLevel.Missing, ToolHealthService.EvaluateFfmpeg(null, null, null, null).Level);
        Assert.Equal("N-118000-gabc", ToolHealthService.ParseFfmpegVersion("ffmpeg version N-118000-gabc Copyright"));
    }

    [Fact]
    public void Ffmpeg_Without_Ffprobe_Is_Warning()
    {
        var h = ToolHealthService.EvaluateFfmpeg(@"C:\ff\ffmpeg.exe", FfLine, null, null);
        Assert.Equal(HealthLevel.Warning, h.Level);
        Assert.Contains("ffprobe", h.Status);
        Assert.Contains("ffprobe", h.Fix);
    }

    [Theory]
    [InlineData("node:v24.18.0", HealthLevel.Ok, "Node.js 24.18.0")]
    [InlineData("node:v22.0.0", HealthLevel.Ok, "Node.js 22.0.0")]
    [InlineData("node:v20.11.1", HealthLevel.Warning, "Node.js 20.11.1")]
    [InlineData("deno:deno 2.3.1 (stable, release, x86_64-pc-windows-msvc)", HealthLevel.Ok, "Deno 2.3.1")]
    [InlineData("deno:deno 2.2.9 (stable)", HealthLevel.Warning, "Deno 2.2.9")]
    [InlineData("deno:deno 1.46.0 (stable)|node:v24.1.0", HealthLevel.Ok, "Node.js 24.1.0")]
    [InlineData("bun:1.2.11", HealthLevel.Ok, "Bun 1.2.11")]
    [InlineData("bun:1.2.10", HealthLevel.Warning, "Bun 1.2.10")]
    [InlineData("qjs:QuickJS version 2024-01-13", HealthLevel.Ok, "QuickJS 2024-01-13")]
    [InlineData("qjs:QuickJS version 2023-12-09", HealthLevel.Ok, "QuickJS 2023-12-09")]
    [InlineData("qjs:QuickJS version 2021-03-27", HealthLevel.Warning, "QuickJS 2021-03-27")]
    [InlineData("qjs:QuickJS-ng version 0.10.1", HealthLevel.Ok, "QuickJS-ng 0.10.1")]
    [InlineData("node:v20.0.0|bun:1.3.0", HealthLevel.Ok, "Bun 1.3.0")]
    [InlineData("node:", HealthLevel.Warning, "Node.js")]
    [InlineData("", HealthLevel.Missing, null)]
    public void JsRuntime_Health(string spec, HealthLevel level, string? version)
    {
        var probes = spec.Split('|', StringSplitOptions.RemoveEmptyEntries).Select(part =>
        {
            var (key, output) = (part[..part.IndexOf(':')], part[(part.IndexOf(':') + 1)..]);
            var rt = key switch { "node" => JsRuntime.Node, "deno" => JsRuntime.Deno, "bun" => JsRuntime.Bun, _ => JsRuntime.QuickJs };
            return new JsProbe(rt, key + ".exe", output.Length == 0 ? null : output);
        }).ToList();

        var h = ToolHealthService.EvaluateJs(probes);
        Assert.Equal(level, h.Level);
        Assert.Equal(version, h.Version);
        if (level != HealthLevel.Ok) Assert.False(string.IsNullOrWhiteSpace(h.Fix));
    }

    [Theory]
    [InlineData(0, new[] { "Current version: stable@2026.11.01", "Updated yt-dlp to stable@2026.12.15" }, true, "2026.12.15")]
    [InlineData(0, new[] { "Latest version: stable@2026.12.15", "yt-dlp is up to date (stable@2026.12.15)" }, true, "mới nhất")]
    [InlineData(1, new[] { "ERROR: You installed yt-dlp with winget. Use that to update" }, false, "winget")]
    public void Summarize_Update(int code, string[] lines, bool success, string contains)
    {
        var r = YtDlpBootstrapper.SummarizeUpdate(code, lines);
        Assert.Equal(success, r.Success);
        Assert.Contains(contains, r.Message);
    }

    [Fact]
    public void Locator_Finds_Only_In_Given_Dirs()
    {
        var dir = Directory.CreateTempSubdirectory("dv-loc-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(dir, "node.exe"), "");
            var loc = new ToolLocator([dir]);
            Assert.Equal(Path.Combine(dir, "node.exe"), loc.Find("node.exe"));
            Assert.Null(loc.Find("ffmpeg.exe"));
            Assert.Equal(ReelTuck.Core.JsRuntime.Node, loc.DetectJsRuntime());

            File.WriteAllText(Path.Combine(dir, "qjs.exe"), "");
            File.WriteAllText(Path.Combine(dir, "deno.exe"), "");
            Assert.Equal([ReelTuck.Core.JsRuntime.Deno, ReelTuck.Core.JsRuntime.Node, ReelTuck.Core.JsRuntime.QuickJs], loc.DetectJsRuntimes());

            Assert.Null(ToolLocator.FfprobeBeside(null));
            File.WriteAllText(Path.Combine(dir, "ffmpeg.exe"), "");
            Assert.Null(ToolLocator.FfprobeBeside(Path.Combine(dir, "ffmpeg.exe")));
            File.WriteAllText(Path.Combine(dir, "ffprobe.exe"), "");
            Assert.Equal(Path.Combine(dir, "ffprobe.exe"), ToolLocator.FfprobeBeside(Path.Combine(dir, "ffmpeg.exe")));
        }
        finally { Directory.Delete(dir, true); }
    }
}

public class ProcessRunnerTests
{
    private static readonly string Cmd = Path.Combine(Environment.SystemDirectory, "cmd.exe");

    [Fact]
    public async Task Captures_Output_And_Exit_Code()
    {
        var lines = new List<string>();
        var code = await ProcessRunner.RunAsync(Cmd, ["/c", "echo hello& exit 3"], l => { lock (lines) lines.Add(l); }, CancellationToken.None);
        Assert.Equal(3, code);
        Assert.Contains("hello", lines);
    }

    [Fact]
    public async Task Cancel_Kills_Entire_Process_Tree()
    {
        ProcessJob? job = null;
        using var cts = new CancellationTokenSource();
        // cmd.exe (cha) → ping.exe (con): mô phỏng yt-dlp → ffmpeg
        var run = ProcessRunner.RunAsync(Cmd, ["/c", "ping -n 60 127.0.0.1 >nul"], null, cts.Token, null, j => job = j);

        var pids = await WaitForChildrenAsync(() => job, 2);
        Assert.True(pids.Count >= 2, "Phải thấy cả tiến trình cha và con trong job");

        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);
        AssertAllExited(pids);
        Assert.Equal(0, ProcessRunner.ActiveCount);
    }

    [Fact]
    public async Task TerminateAll_Kills_Running_Trees_On_App_Close()
    {
        ProcessJob? job = null;
        var run = ProcessRunner.RunAsync(Cmd, ["/c", "ping -n 60 127.0.0.1 >nul"], null, CancellationToken.None, null, j => job = j);
        var pids = await WaitForChildrenAsync(() => job, 2);

        ProcessRunner.TerminateAll();
        await run.WaitAsync(TimeSpan.FromSeconds(10));
        AssertAllExited(pids);
    }

    [Fact]
    public void Disposing_Job_Kills_Children_Even_Without_Cancel()
    {
        var p = Process.Start(new ProcessStartInfo(Cmd, "/c ping -n 60 127.0.0.1 >nul") { UseShellExecute = false, CreateNoWindow = true })!;
        var job = new ProcessJob();
        Assert.True(job.TryAdd(p));
        var deadline = DateTime.UtcNow.AddSeconds(10);
        IReadOnlyList<int> pids;
        do { pids = job.GetProcessIds(); } while (pids.Count < 2 && DateTime.UtcNow < deadline);

        job.Dispose(); // giống như app bị tắt đột ngột: hệ điều hành đóng handle → kill cả cây
        Assert.True(p.WaitForExit(5000));
        AssertAllExited(pids);
    }

    private static async Task<IReadOnlyList<int>> WaitForChildrenAsync(Func<ProcessJob?> job, int count)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < deadline)
        {
            var ids = job()?.GetProcessIds() ?? [];
            if (ids.Count >= count) return ids;
            await Task.Delay(50);
        }
        return job()?.GetProcessIds() ?? [];
    }

    private static void AssertAllExited(IEnumerable<int> pids)
    {
        foreach (var pid in pids)
        {
            try
            {
                using var p = Process.GetProcessById(pid);
                Assert.True(p.WaitForExit(5000), $"PID {pid} vẫn còn chạy");
            }
            catch (ArgumentException) { /* đã thoát */ }
        }
    }
}

public class MiscTests
{
    [Fact]
    public void Formats_Vietnamese()
    {
        Assert.Equal("10,5 MB", ViFormat.Bytes((long)(10.5 * 1024 * 1024)));
        Assert.Equal("512 B", ViFormat.Bytes(512));
        Assert.Equal("2,0 MB/s", ViFormat.Speed(2 * 1024 * 1024));
        Assert.Equal("còn 35 giây", ViFormat.Eta(TimeSpan.FromSeconds(35)));
        Assert.Equal("còn 2 phút 05 giây", ViFormat.Eta(TimeSpan.FromSeconds(125)));
        Assert.Equal("còn 1 giờ 03 phút", ViFormat.Eta(TimeSpan.FromMinutes(63)));
    }

    [Fact]
    public void Fold_Removes_Diacritics()
    {
        Assert.Equal("khong co tieng", VietnameseText.Fold("Không có tiếng"));
        Assert.Equal("duong dan", VietnameseText.Fold("Đường dẫn"));
        Assert.True(VietnameseText.MatchesAll("Video tải về không có tiếng hoặc không đạt 1080p", "khong tieng"));
        Assert.False(VietnameseText.MatchesAll("Video tải về", "facebook"));
    }

    [Fact]
    public void Downloads_Folder_Is_Resolved_Dynamically()
    {
        var d = KnownFolders.Downloads;
        Assert.True(Path.IsPathRooted(d));
        Assert.Equal(d, new AppSettings().ResolveDownloadFolder());
        Assert.Equal(@"D:\Video", new AppSettings { DownloadFolder = @"D:\Video" }.ResolveDownloadFolder());
    }

    [Fact]
    public void Settings_And_History_Roundtrip()
    {
        var dir = Directory.CreateTempSubdirectory("dv-store-").FullName;
        try
        {
            var s = new SettingsStore(dir);
            s.Current.Theme = AppTheme.Dark;
            s.Current.HasSeenWelcome = true;
            s.Current.DefaultQuality = VideoQuality.P720;
            s.Save();
            var s2 = new SettingsStore(dir);
            Assert.Equal(AppTheme.Dark, s2.Current.Theme);
            Assert.True(s2.Current.HasSeenWelcome);
            Assert.Equal(VideoQuality.P720, s2.Current.DefaultQuality);
            Assert.Contains("\"Dark\"", File.ReadAllText(Path.Combine(dir, "settings.json")));

            var h = new HistoryStore(dir);
            var e = new HistoryEntry { Url = "https://youtu.be/a", Title = "Nghe mà thấm 😢", Success = true };
            h.Add(e);
            var h2 = new HistoryStore(dir);
            Assert.Single(h2.Items);
            Assert.Equal("Nghe mà thấm 😢", h2.Items[0].Title);
            h2.Remove(e.Id);
            Assert.Empty(new HistoryStore(dir).Items);
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void Corrupt_Settings_Fall_Back_To_Defaults()
    {
        var dir = Directory.CreateTempSubdirectory("dv-bad-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(dir, "settings.json"), "{ not json");
            var s = new SettingsStore(dir);
            Assert.Equal(AppTheme.System, s.Current.Theme);
            Assert.True(File.Exists(Path.Combine(dir, "settings.json.bak")));
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void Download_Service_Cleans_File_Name_After_Download()
    {
        var dir = Directory.CreateTempSubdirectory("dv-dl-").FullName;
        try
        {
            var raw = Path.Combine(dir, "Hay quá 😍 ｜ Phần 1 [abc123].mp4");
            File.WriteAllText(raw, "x");
            var cleaned = DownloadService.TryCleanName(raw, null);
            Assert.Equal(Path.Combine(dir, "Hay quá - Phần 1 [abc123].mp4"), cleaned);
            Assert.True(File.Exists(cleaned));

            // Không biết đường dẫn chính xác → tìm theo [id]
            Assert.Equal(cleaned, DownloadService.ResolveFinalPath(Path.Combine(dir, "missing.mp4"), "abc123", dir));
        }
        finally { Directory.Delete(dir, true); }
    }
}
