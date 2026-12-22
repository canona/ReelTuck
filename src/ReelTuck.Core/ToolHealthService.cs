using System.Globalization;
using System.Text.RegularExpressions;

namespace ReelTuck.Core;

public enum HealthLevel { Ok, Warning, Missing }

public sealed record ToolHealth(
    string Key,
    string Name,
    string Purpose,
    HealthLevel Level,
    string? Version,
    string? Path,
    string Status,
    string? Fix);

/// <summary>Một JS runtime tìm thấy trên máy cùng dòng phiên bản nó in ra (null nếu không chạy được).</summary>
public sealed record JsProbe(JsRuntime Runtime, string Path, string? Output);

/// <summary>
/// Kiểm tra thực tế yt-dlp, ffmpeg/ffprobe và JS runtime (Deno / Node.js / Bun / QuickJS)
/// bằng cách chạy lệnh xem phiên bản.
/// </summary>
public sealed class ToolHealthService(ToolLocator tools)
{
    public const string KeyYtDlp = "yt-dlp";
    public const string KeyFfmpeg = "ffmpeg";
    public const string KeyJs = "js";

    // Phiên bản JS runtime tối thiểu theo yt-dlp 2026.12.06 (yt-dlp-ejs).
    public static readonly Version MinDeno = new(2, 3, 0);
    public const int MinNodeMajor = 22;
    public static readonly Version MinBun = new(1, 2, 11);
    public static readonly DateOnly MinQuickJs = new(2023, 12, 9);
    public const int YtDlpStaleDays = 60;

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(25);

    public async Task<IReadOnlyList<ToolHealth>> CheckAllAsync(CancellationToken ct = default)
    {
        var yt = CheckYtDlpAsync(ct);
        var ff = CheckFfmpegAsync(ct);
        var js = CheckJsAsync(ct);
        return [await yt.ConfigureAwait(false), await ff.ConfigureAwait(false), await js.ConfigureAwait(false)];
    }

    public async Task<ToolHealth> CheckYtDlpAsync(CancellationToken ct = default)
    {
        var path = tools.Find("yt-dlp.exe");
        var output = path == null ? null : await FirstLineAsync(path, "--version", ct).ConfigureAwait(false);
        return EvaluateYtDlp(path, output, DateOnly.FromDateTime(DateTime.Today));
    }

    public async Task<ToolHealth> CheckFfmpegAsync(CancellationToken ct = default)
    {
        var ffmpeg = tools.Find("ffmpeg.exe");
        var ffprobe = ToolLocator.FfprobeBeside(ffmpeg);
        var ffmpegOut = ffmpeg == null ? null : FirstLineAsync(ffmpeg, "-version", ct);
        var ffprobeOut = ffprobe == null ? null : FirstLineAsync(ffprobe, "-version", ct);
        return EvaluateFfmpeg(ffmpeg, ffmpegOut == null ? null : await ffmpegOut.ConfigureAwait(false),
            ffprobe, ffprobeOut == null ? null : await ffprobeOut.ConfigureAwait(false));
    }

    public async Task<ToolHealth> CheckJsAsync(CancellationToken ct = default)
    {
        var probes = ToolLocator.JsRuntimeExes
            .Select(r => (r.Runtime, Path: tools.Find(r.Exe)))
            .Where(r => r.Path != null)
            .Select(async r => new JsProbe(r.Runtime, r.Path!,
                // QuickJS không có --version: "qjs -h" in phiên bản ở dòng đầu rồi thoát với mã 1
                r.Runtime == JsRuntime.QuickJs
                    ? await FirstLineAsync(r.Path!, "-h", ct, anyExitCode: true).ConfigureAwait(false)
                    : await FirstLineAsync(r.Path!, "--version", ct).ConfigureAwait(false)))
            .ToList();
        return EvaluateJs(await Task.WhenAll(probes).ConfigureAwait(false));
    }

    private static async Task<string?> FirstLineAsync(string exe, string arg, CancellationToken ct, bool anyExitCode = false)
    {
        var lines = await ProcessRunner.CaptureAsync(exe, [arg], Timeout, ct, anyExitCode).ConfigureAwait(false);
        return lines?.FirstOrDefault(l => !string.IsNullOrWhiteSpace(l))?.Trim();
    }

    // ---------- Đánh giá (hàm thuần, có unit test) ----------

    private const string YtPurpose = "Công cụ tải video chính, cần cập nhật thường xuyên.";
    private const string FfPurpose = "Ghép hình & tiếng chất lượng cao thành MP4; ffprobe cần để xuất MP3.";
    private const string JsPurpose = "Cần cho YouTube theo yêu cầu mới của yt-dlp.";

    public static ToolHealth EvaluateYtDlp(string? path, string? versionOutput, DateOnly today)
    {
        if (path == null)
            return new(KeyYtDlp, "yt-dlp", YtPurpose, HealthLevel.Warning, null, null,
                "Chưa có — sẽ tự tải về khi bạn bấm Tải xuống lần đầu.",
                "Bấm \"Cập nhật ngay\" để tải về luôn bây giờ.");

        if (versionOutput == null)
            return new(KeyYtDlp, "yt-dlp", YtPurpose, HealthLevel.Missing, null, path,
                "Có file nhưng không chạy được.",
                "Bấm \"Cập nhật ngay\" để tải lại bản mới.");

        var date = ParseYtDlpDate(versionOutput);
        if (date is { } d && today.DayNumber - d.DayNumber > YtDlpStaleDays)
            return new(KeyYtDlp, "yt-dlp", YtPurpose, HealthLevel.Warning, versionOutput, path,
                $"Bản đã cũ ({today.DayNumber - d.DayNumber} ngày) — dễ bị lỗi khi tải.",
                "Bấm \"Cập nhật ngay\".");

        return new(KeyYtDlp, "yt-dlp", YtPurpose, HealthLevel.Ok, versionOutput, path, "Hoạt động tốt", null);
    }

    public static ToolHealth EvaluateFfmpeg(string? ffmpegPath, string? ffmpegOutput, string? ffprobePath, string? ffprobeOutput)
    {
        const string name = "ffmpeg / ffprobe";
        if (ffmpegPath == null || ffmpegOutput == null)
            return new(KeyFfmpeg, name, FfPurpose, HealthLevel.Missing, null, ffmpegPath,
                "Chưa có — video chỉ tải được tối đa khoảng 360p và không xuất được MP3.",
                "Cài bằng lệnh \"winget install Gyan.FFmpeg\" (đã gồm ffprobe) hoặc chép ffmpeg.exe và ffprobe.exe " +
                "vào cạnh ReelTuck.exe, rồi bấm Kiểm tra ngay.");

        var version = ParseFfmpegVersion(ffmpegOutput);
        if (ffprobePath == null || ffprobeOutput == null)
            return new(KeyFfmpeg, name, FfPurpose, HealthLevel.Warning, version, ffmpegPath,
                "Có ffmpeg nhưng thiếu ffprobe — video MP4 vẫn tải bình thường, riêng \"Chỉ âm thanh\" sẽ lưu M4A thay vì MP3.",
                "Chép ffprobe.exe vào cùng thư mục với ffmpeg.exe, hoặc cài bản đầy đủ bằng lệnh \"winget install Gyan.FFmpeg\".");

        return new(KeyFfmpeg, name, FfPurpose, HealthLevel.Ok, version, ffmpegPath, "Hoạt động tốt (có cả ffprobe)", null);
    }

    /// <summary>Chọn runtime đầu tiên (theo thứ tự ưu tiên) đủ phiên bản; nếu không có thì báo runtime cũ / thiếu.</summary>
    public static ToolHealth EvaluateJs(IReadOnlyList<JsProbe> probes)
    {
        const string name = "JS Runtime (Deno / Node.js / Bun / QuickJS)";
        var inspected = probes
            .OrderBy(p => p.Runtime)
            .Select(p => (Probe: p, Info: p.Output == null ? null : InspectJsVersion(p.Runtime, p.Output)))
            .ToList();

        foreach (var (probe, info) in inspected)
        {
            if (info is { MeetsMinimum: true })
                return new(KeyJs, name, JsPurpose, HealthLevel.Ok, info.Value.Display, probe.Path, "Hoạt động tốt", null);
        }

        var upgradeHint = $"Cách dễ nhất: cài Node.js bản LTS (từ {MinNodeMajor} trở lên) tại nodejs.org rồi mở lại ReelTuck. " +
                          $"Cũng dùng được Deno {MinDeno}+, Bun {MinBun}+ hoặc QuickJS {MinQuickJs:yyyy-MM-dd}+.";
        if (inspected.Count > 0)
        {
            var (probe, info) = inspected[0];
            var label = JsRuntimeName(probe.Runtime);
            return new(KeyJs, name, JsPurpose, HealthLevel.Warning, info?.Display ?? label, probe.Path,
                info == null ? $"Có {label} nhưng không đọc được phiên bản — YouTube có thể không tải được."
                             : "Phiên bản cũ — YouTube có thể không tải được.",
                upgradeHint);
        }

        return new(KeyJs, name, JsPurpose, HealthLevel.Missing, null, null,
            "Chưa có — YouTube có thể không tải được (Facebook, TikTok vẫn bình thường).",
            upgradeHint);
    }

    public static string JsRuntimeName(JsRuntime runtime) => runtime switch
    {
        JsRuntime.Deno => "Deno",
        JsRuntime.Node => "Node.js",
        JsRuntime.Bun => "Bun",
        JsRuntime.QuickJs => "QuickJS",
        _ => "JS runtime",
    };

    /// <summary>Đọc dòng phiên bản của từng runtime; null nếu không nhận ra.</summary>
    public static (string Display, bool MeetsMinimum)? InspectJsVersion(JsRuntime runtime, string output)
    {
        switch (runtime)
        {
            case JsRuntime.Deno when ParseDenoVersion(output) is { } v:
                return ($"Deno {v}", v >= MinDeno);
            case JsRuntime.Node when ParseNodeVersion(output) is { } v:
                return ($"Node.js {v}", v.Major >= MinNodeMajor);
            case JsRuntime.Bun when ParseNodeVersion(output) is { } v:
                return ($"Bun {v}", v >= MinBun);
            case JsRuntime.QuickJs:
                // quickjs-ng đánh số kiểu semver và đều mới hơn bản QuickJS tối thiểu
                var ng = Regex.Match(output, @"QuickJS-ng version (?<v>\d+\.\d+\.\d+)", RegexOptions.IgnoreCase);
                if (ng.Success) return ($"QuickJS-ng {ng.Groups["v"].Value}", true);
                return ParseQuickJsDate(output) is { } d ? ($"QuickJS {d:yyyy-MM-dd}", d >= MinQuickJs) : null;
            default:
                return null;
        }
    }

    public static DateOnly? ParseYtDlpDate(string version)
    {
        var m = Regex.Match(version, @"(?<y>\d{4})\.(?<m>\d{2})\.(?<d>\d{2})");
        if (!m.Success) return null;
        try
        {
            return new DateOnly(int.Parse(m.Groups["y"].Value, CultureInfo.InvariantCulture),
                int.Parse(m.Groups["m"].Value, CultureInfo.InvariantCulture),
                int.Parse(m.Groups["d"].Value, CultureInfo.InvariantCulture));
        }
        catch (ArgumentOutOfRangeException)
        {
            return null;
        }
    }

    /// <summary>"ffmpeg version 7.1-full_build-www.gyan.dev Copyright..." → "7.1".</summary>
    public static string ParseFfmpegVersion(string line)
    {
        var m = Regex.Match(line, @"ffmpeg version (?<v>\S+)");
        if (!m.Success) return line;
        var v = m.Groups["v"].Value;
        var short_ = Regex.Match(v, @"^n?(?<num>\d+(?:\.\d+)+)");
        return short_.Success ? short_.Groups["num"].Value : v;
    }

    /// <summary>"v24.18.0" → 24.18.0.</summary>
    public static Version? ParseNodeVersion(string line)
    {
        var m = Regex.Match(line, @"v?(?<v>\d+\.\d+\.\d+)");
        return m.Success && Version.TryParse(m.Groups["v"].Value, out var v) ? v : null;
    }

    /// <summary>"QuickJS version 2024-01-13" → 2024-01-13.</summary>
    public static DateOnly? ParseQuickJsDate(string line)
    {
        var m = Regex.Match(line, @"QuickJS version (?<y>\d{4})-(?<m>\d{2})-(?<d>\d{2})", RegexOptions.IgnoreCase);
        if (!m.Success) return null;
        try
        {
            return new DateOnly(int.Parse(m.Groups["y"].Value, CultureInfo.InvariantCulture),
                int.Parse(m.Groups["m"].Value, CultureInfo.InvariantCulture),
                int.Parse(m.Groups["d"].Value, CultureInfo.InvariantCulture));
        }
        catch (ArgumentOutOfRangeException)
        {
            return null;
        }
    }

    /// <summary>"deno 2.3.1 (stable, release, x86_64-pc-windows-msvc)" → 2.3.1.</summary>
    public static Version? ParseDenoVersion(string line)
    {
        var m = Regex.Match(line, @"deno (?<v>\d+\.\d+\.\d+)");
        return m.Success && Version.TryParse(m.Groups["v"].Value, out var v) ? v : null;
    }
}
