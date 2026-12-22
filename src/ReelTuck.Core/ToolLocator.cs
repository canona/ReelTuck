namespace ReelTuck.Core;

/// <summary>
/// Tìm yt-dlp / ffmpeg / ffprobe / JS runtime theo thứ tự: cạnh app → app\tools → %LOCALAPPDATA%\ReelTuck → PATH.
/// PATH được đọc lại từ registry (User + Machine) để nhận cả công cụ vừa cài mà không cần mở lại app.
/// </summary>
public sealed class ToolLocator
{
    public static string DataDir { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ReelTuck");

    private readonly IReadOnlyList<string>? _overrideDirs;

    public ToolLocator() { }

    /// <summary>Chỉ tìm trong các thư mục chỉ định (dùng cho test).</summary>
    public ToolLocator(IEnumerable<string> searchDirs) => _overrideDirs = searchDirs.ToList();

    public string? Find(string exeName)
    {
        foreach (var dir in SearchDirs())
        {
            try
            {
                var path = Path.Combine(dir, exeName);
                if (File.Exists(path)) return path;
            }
            catch (ArgumentException) { }
        }
        return null;
    }

    /// <summary>Tên file thực thi của từng JS runtime, theo thứ tự ưu tiên.</summary>
    public static IReadOnlyList<(JsRuntime Runtime, string Exe)> JsRuntimeExes { get; } =
    [
        (JsRuntime.Deno, "deno.exe"),
        (JsRuntime.Node, "node.exe"),
        (JsRuntime.Bun, "bun.exe"),
        (JsRuntime.QuickJs, "qjs.exe"),
    ];

    /// <summary>Mọi JS runtime có trên máy, theo thứ tự ưu tiên.</summary>
    public IReadOnlyList<JsRuntime> DetectJsRuntimes() =>
        JsRuntimeExes.Where(r => Find(r.Exe) != null).Select(r => r.Runtime).ToList();

    /// <summary>JS runtime ưu tiên nhất có trên máy, hoặc None.</summary>
    public JsRuntime DetectJsRuntime() => DetectJsRuntimes().FirstOrDefault();

    /// <summary>
    /// yt-dlp tìm ffprobe trong cùng thư mục với file ffmpeg được chỉ định qua --ffmpeg-location,
    /// nên chỉ tính ffprobe nằm cạnh ffmpeg.
    /// </summary>
    public static string? FfprobeBeside(string? ffmpegPath)
    {
        if (ffmpegPath == null) return null;
        var path = Path.Combine(Path.GetDirectoryName(ffmpegPath) ?? "", "ffprobe.exe");
        return File.Exists(path) ? path : null;
    }

    /// <summary>Chuỗi PATH đầy đủ để truyền cho tiến trình con (yt-dlp cần tự tìm JS runtime).</summary>
    public string BuildSearchPath() => string.Join(Path.PathSeparator, SearchDirs());

    public IEnumerable<string> SearchDirs()
    {
        if (_overrideDirs != null) return _overrideDirs;

        var dirs = new List<string>
        {
            AppContext.BaseDirectory,
            Path.Combine(AppContext.BaseDirectory, "tools"),
            DataDir,
        };
        foreach (var target in new[] { EnvironmentVariableTarget.Process, EnvironmentVariableTarget.User, EnvironmentVariableTarget.Machine })
        {
            var path = Environment.GetEnvironmentVariable("PATH", target) ?? "";
            dirs.AddRange(path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(d => Environment.ExpandEnvironmentVariables(d.Trim('"'))));
        }
        return dirs.Where(d => d.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }
}
