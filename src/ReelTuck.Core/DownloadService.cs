namespace ReelTuck.Core;

/// <summary>Điều phối 1 lượt tải: dựng tham số, chạy yt-dlp, theo dõi tiến độ, xác định file kết quả.</summary>
public sealed class DownloadService(ToolLocator tools)
{
    public async Task<DownloadResult> DownloadAsync(
        DownloadRequest request,
        string ytDlpPath,
        IProgress<DownloadSnapshot>? progress,
        Action<string>? log,
        CancellationToken ct)
    {
        Directory.CreateDirectory(request.OutputFolder);

        var ffmpeg = tools.Find("ffmpeg.exe");
        var ffprobe = ToolLocator.FfprobeBeside(ffmpeg);
        var js = tools.DetectJsRuntimes();
        var args = YtDlpArgsBuilder.Build(request, ffmpeg, js, ffprobe != null);
        var env = new Dictionary<string, string> { ["PATH"] = tools.BuildSearchPath() };

        log?.Invoke($"> yt-dlp: {ytDlpPath}");
        log?.Invoke($"> ffmpeg: {ffmpeg ?? "(không có)"} | ffprobe: {(ffprobe != null ? "có" : "không")} | " +
                    $"JS runtime: {(js.Count == 0 ? "(không có)" : string.Join(", ", js))}");
        log?.Invoke($"> Tải: {request.Url}");

        var tracker = new DownloadTracker();
        var exit = await ProcessRunner.RunAsync(ytDlpPath, args, line =>
        {
            log?.Invoke(line);
            var parsed = tracker.Feed(line);
            if (parsed.Kind != YtDlpLineKind.Other) progress?.Report(tracker.Snapshot());
        }, ct, env).ConfigureAwait(false);

        if (exit != 0)
        {
            var errors = tracker.Errors;
            var kind = ErrorClassifier.Classify(errors, tracker.Warnings);
            return new DownloadResult(false, null, null, tracker.Title, kind, errors.LastOrDefault(), exit);
        }

        var path = ResolveFinalPath(tracker.FinalPath, tracker.VideoId, request.OutputFolder);
        if (path != null) path = TryCleanName(path, log);

        tracker.MarkCompleted();
        progress?.Report(tracker.Snapshot());

        long? size = path != null && File.Exists(path) ? new FileInfo(path).Length : null;
        var title = path != null ? FileNameSanitizer.TitleFromFileName(path) : tracker.Title;
        return new DownloadResult(true, path, size, title, ErrorKind.None, null, 0);
    }

    internal static string? ResolveFinalPath(string? reported, string? videoId, string folder)
    {
        if (reported != null && File.Exists(reported)) return Path.GetFullPath(reported);
        if (string.IsNullOrEmpty(videoId) || !Directory.Exists(folder)) return reported;

        // Dự phòng: tìm file mới nhất mang mã video "[id]" trong thư mục lưu
        return new DirectoryInfo(folder)
            .EnumerateFiles($"*[{videoId}]*") // Windows: '[' ']' là ký tự thường, không phải wildcard
            .Where(f => !f.Name.EndsWith(".part", StringComparison.OrdinalIgnoreCase)
                     && !f.Name.EndsWith(".ytdl", StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(f => f.LastWriteTimeUtc)
            .FirstOrDefault()?.FullName ?? reported;
    }

    /// <summary>Đổi tên file vừa tải thành tên sạch (bỏ emoji, ký tự lạ) nếu cần và không trùng file khác.</summary>
    internal static string TryCleanName(string path, Action<string>? log)
    {
        try
        {
            var dir = Path.GetDirectoryName(path)!;
            var name = Path.GetFileName(path);
            var clean = FileNameSanitizer.CleanFileName(name, FileNameSanitizer.MaxFileNameLength(dir));
            if (clean == name) return path;

            var target = Path.Combine(dir, clean);
            if (File.Exists(target)) return path;
            File.Move(path, target);
            log?.Invoke($"> Đổi tên cho gọn: {clean}");
            return target;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return path;
        }
    }
}
