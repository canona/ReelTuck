using System.Text.RegularExpressions;

namespace ReelTuck.Core;

public sealed record UpdateResult(bool Success, string Message);

/// <summary>Tải yt-dlp.exe về %LOCALAPPDATA%\ReelTuck nếu máy chưa có, và cập nhật bằng "yt-dlp -U".</summary>
public sealed class YtDlpBootstrapper(ToolLocator tools)
{
    public const string DownloadUrl = "https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp.exe";

    private static readonly HttpClient Http = CreateHttp();

    public string? FindExisting() => tools.Find("yt-dlp.exe");

    public async Task<string> EnsureAsync(IProgress<double>? progress, CancellationToken ct)
    {
        return FindExisting() ?? await DownloadFreshAsync(progress, ct).ConfigureAwait(false);
    }

    /// <summary>Tải bản mới nhất vào thư mục riêng của ReelTuck (thư mục này được ưu tiên hơn PATH).</summary>
    public async Task<string> DownloadFreshAsync(IProgress<double>? progress, CancellationToken ct)
    {
        Directory.CreateDirectory(ToolLocator.DataDir);
        var target = Path.Combine(ToolLocator.DataDir, "yt-dlp.exe");
        var tmp = target + ".part";

        using (var resp = await Http.GetAsync(DownloadUrl, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false))
        {
            resp.EnsureSuccessStatusCode();
            var total = resp.Content.Headers.ContentLength ?? 0;
            await using var src = await resp.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
            await using var dst = File.Create(tmp);
            var buffer = new byte[81920];
            long done = 0;
            int n;
            while ((n = await src.ReadAsync(buffer, ct).ConfigureAwait(false)) > 0)
            {
                await dst.WriteAsync(buffer.AsMemory(0, n), ct).ConfigureAwait(false);
                done += n;
                if (total > 0) progress?.Report(done * 100d / total);
            }
        }

        File.Move(tmp, target, overwrite: true);
        return target;
    }

    /// <summary>Tải (nếu chưa có) hoặc cập nhật yt-dlp lên bản mới nhất.</summary>
    public async Task<UpdateResult> UpdateAsync(Action<string>? onLine, CancellationToken ct)
    {
        var exe = FindExisting();
        if (exe == null)
        {
            await DownloadFreshAsync(null, ct).ConfigureAwait(false);
            return new UpdateResult(true, "Đã tải yt-dlp bản mới nhất.");
        }

        var lines = new List<string>();
        var code = await ProcessRunner.RunAsync(exe, ["-U"], l =>
        {
            lock (lines) lines.Add(l);
            onLine?.Invoke(l);
        }, ct).ConfigureAwait(false);

        var result = SummarizeUpdate(code, lines);
        if (result.Success || !IsManagedInstall(lines)) return result;

        // yt-dlp cài qua winget/pip không tự cập nhật được → tải 1 bản riêng cho ReelTuck
        await DownloadFreshAsync(null, ct).ConfigureAwait(false);
        return new UpdateResult(true, "Đã tải bản yt-dlp mới nhất dành riêng cho ReelTuck.");
    }

    public static UpdateResult SummarizeUpdate(int exitCode, IReadOnlyList<string> lines)
    {
        var all = string.Join('\n', lines);
        var updated = Regex.Match(all, @"Updated yt-dlp to (?:\w+@)?(?<v>[\w.]+)");
        if (updated.Success) return new UpdateResult(true, $"Đã cập nhật yt-dlp lên bản {updated.Groups["v"].Value}.");

        var upToDate = Regex.Match(all, @"yt-dlp is up to date \((?:\w+@)?(?<v>[\w.]+)\)");
        if (upToDate.Success) return new UpdateResult(true, $"yt-dlp đã là bản mới nhất ({upToDate.Groups["v"].Value}).");

        if (exitCode == 0) return new UpdateResult(true, "Đã kiểm tra cập nhật yt-dlp.");

        var err = lines.LastOrDefault(l => l.StartsWith("ERROR:", StringComparison.Ordinal))?[6..].Trim();
        return new UpdateResult(false, "Cập nhật không thành công" + (err != null ? ": " + err : "."));
    }

    private static bool IsManagedInstall(IEnumerable<string> lines) =>
        lines.Any(l => l.Contains("winget", StringComparison.OrdinalIgnoreCase)
                    || l.Contains("pip", StringComparison.OrdinalIgnoreCase)
                    || l.Contains("package manager", StringComparison.OrdinalIgnoreCase)
                    || l.Contains("Permission denied", StringComparison.OrdinalIgnoreCase));

    private static HttpClient CreateHttp()
    {
        var http = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("ReelTuck (+https://github.com/canona/ReelTuck)");
        return http;
    }
}
