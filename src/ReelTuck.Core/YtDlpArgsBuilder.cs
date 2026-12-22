namespace ReelTuck.Core;

/// <summary>Dựng tham số dòng lệnh cho yt-dlp (giữ nguyên cấu hình đã chạy tốt ở bản WinForms).</summary>
public static class YtDlpArgsBuilder
{
    /// <param name="jsRuntimes">JS runtime có trên máy (xem <see cref="ToolLocator.DetectJsRuntimes"/>).</param>
    /// <param name="hasFfprobe">Có ffprobe cạnh ffmpeg: cần để tách âm thanh ra MP3.</param>
    public static List<string> Build(
        DownloadRequest request, string? ffmpegPath, IReadOnlyCollection<JsRuntime> jsRuntimes, bool hasFfprobe = true)
    {
        var budget = FileNameSanitizer.TitleByteBudget(request.OutputFolder);
        var args = new List<string>
        {
            "--newline", "--no-playlist", "--no-mtime", "--encoding", "utf-8", "--windows-filenames",
            "-P", request.OutputFolder,
            "-o", $"%(title).{budget}B [%(id)s].%(ext)s",
        };

        if (ffmpegPath != null) args.AddRange(["--ffmpeg-location", ffmpegPath]);

        // YouTube cần JS runtime để giải mã link. yt-dlp mặc định chỉ bật Deno; các runtime khác
        // (Node.js, Bun, QuickJS) phải bật bằng --js-runtimes (cờ cộng dồn, không tắt Deno).
        // Bật mọi runtime có trên máy để yt-dlp tự chọn cái đủ phiên bản.
        foreach (var rt in jsRuntimes)
        {
            if (JsRuntimeFlag(rt) is { } flag) args.AddRange(["--js-runtimes", flag]);
        }

        if (request.Quality == VideoQuality.AudioOnly)
        {
            if (ffmpegPath != null && hasFfprobe)
                args.AddRange(["-f", "ba/b", "-x", "--audio-format", "mp3", "--audio-quality", "0"]);
            else
                args.AddRange(["-f", "ba[ext=m4a]/ba/b"]);
        }
        else
        {
            var maxHeight = QualityInfo.MaxHeight(request.Quality);
            // Ưu tiên độ phân giải (có giới hạn), sau đó ưu tiên mp4/m4a để dễ phát trên Windows
            args.AddRange(["-S", maxHeight is { } h ? $"res:{h},ext:mp4:m4a" : "res,ext:mp4:m4a"]);
            if (ffmpegPath != null)
                args.AddRange(["-f", "bv*+ba/b", "--merge-output-format", "mp4"]);
            else
                args.AddRange(["-f", "b"]);
        }

        args.AddRange(["--", request.Url]);
        return args;
    }

    /// <summary>Tên runtime theo cú pháp "--js-runtimes"; Deno bật sẵn nên không cần cờ.</summary>
    public static string? JsRuntimeFlag(JsRuntime runtime) => runtime switch
    {
        JsRuntime.Node => "node",
        JsRuntime.Bun => "bun",
        JsRuntime.QuickJs => "quickjs",
        _ => null,
    };
}
