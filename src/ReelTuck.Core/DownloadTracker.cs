namespace ReelTuck.Core;

/// <summary>
/// Gom các dòng yt-dlp thành trạng thái tổng của 1 lượt tải: giai đoạn, tiến độ gộp nhiều phần
/// (hình + tiếng), tên video, đường dẫn file cuối cùng, danh sách lỗi/cảnh báo. Thread-safe.
/// </summary>
public sealed class DownloadTracker
{
    private readonly object _gate = new();
    private readonly List<string> _errors = [];
    private readonly List<string> _warnings = [];

    private DownloadStage _stage = DownloadStage.Preparing;
    private int _partCount = 1;
    private int _partIndex = -1;
    private double? _partPercent;
    private long? _total;
    private long? _downloaded;
    private double? _speed;
    private TimeSpan? _eta;
    private string? _finalPath;
    private string? _videoId;
    private string? _title;

    public DownloadStage Stage { get { lock (_gate) return _stage; } }
    public string? FinalPath { get { lock (_gate) return _finalPath; } }
    public string? VideoId { get { lock (_gate) return _videoId; } }
    public string? Title { get { lock (_gate) return _title; } }
    public IReadOnlyList<string> Errors { get { lock (_gate) return _errors.ToArray(); } }
    public IReadOnlyList<string> Warnings { get { lock (_gate) return _warnings.ToArray(); } }

    public YtDlpLine Feed(string raw)
    {
        var line = YtDlpOutputParser.ParseLine(raw);
        lock (_gate) Apply(line);
        return line;
    }

    public void MarkCompleted()
    {
        lock (_gate) _stage = DownloadStage.Completed;
    }

    private void Apply(YtDlpLine l)
    {
        switch (l.Kind)
        {
            case YtDlpLineKind.Extracting:
                if (_stage == DownloadStage.Preparing) _stage = DownloadStage.FetchingInfo;
                if (_videoId == null && l.VideoId is { Length: > 0 } id) _videoId = id;
                break;

            case YtDlpLineKind.FormatsSelected:
                _videoId = l.VideoId;
                _partCount = Math.Max(1, l.FormatCount ?? 1);
                if (_stage == DownloadStage.Preparing) _stage = DownloadStage.FetchingInfo;
                break;

            case YtDlpLineKind.Destination:
                _stage = DownloadStage.Downloading;
                _partIndex = Math.Min(_partIndex + 1, _partCount - 1);
                _partPercent = 0;
                _total = _downloaded = null;
                _speed = null;
                _eta = null;
                SetTitleFrom(l.Path!);
                if (_partCount == 1) _finalPath = l.Path;
                break;

            case YtDlpLineKind.Progress:
                if (_stage is DownloadStage.Preparing or DownloadStage.FetchingInfo) _stage = DownloadStage.Downloading;
                if (_partIndex < 0) _partIndex = 0;
                _partPercent = l.Percent ?? _partPercent;
                _total = l.TotalBytes ?? _total;
                _downloaded = l.DownloadedBytes ?? _downloaded;
                _speed = l.SpeedBytesPerSecond;
                _eta = l.Eta;
                break;

            case YtDlpLineKind.AlreadyDownloaded:
                _stage = DownloadStage.Downloading;
                _partIndex = _partCount - 1;
                _partPercent = 100;
                _finalPath = l.Path;
                SetTitleFrom(l.Path!);
                break;

            case YtDlpLineKind.Merging:
                _stage = DownloadStage.Merging;
                _finalPath = l.Path;
                SetTitleFrom(l.Path!);
                break;

            case YtDlpLineKind.ExtractAudio:
                _stage = DownloadStage.ConvertingAudio;
                _finalPath = l.Path;
                break;

            case YtDlpLineKind.Fixup:
            case YtDlpLineKind.DeletingOriginal:
                if (_stage == DownloadStage.Downloading) _stage = DownloadStage.Finalizing;
                break;

            case YtDlpLineKind.Error:
                _errors.Add(l.Message ?? l.Text);
                break;

            case YtDlpLineKind.Warning:
                _warnings.Add(l.Message ?? l.Text);
                break;
        }
    }

    private void SetTitleFrom(string path)
    {
        var t = FileNameSanitizer.TitleFromFileName(path);
        if (t.Length > 0) _title = t;
    }

    public DownloadSnapshot Snapshot()
    {
        lock (_gate)
        {
            double? overall = _stage switch
            {
                DownloadStage.Downloading => (Math.Max(0, _partIndex) * 100d + (_partPercent ?? 0)) / _partCount,
                DownloadStage.Completed => 100,
                _ => null, // đang lấy thông tin / ghép / chuyển đổi: thanh chạy vô định
            };
            return new DownloadSnapshot
            {
                Stage = _stage,
                Title = _title,
                Percent = overall is { } p ? Math.Clamp(p, 0, 100) : null,
                DownloadedBytes = _downloaded,
                TotalBytes = _total,
                SpeedBytesPerSecond = _speed,
                Eta = _eta,
                PartIndex = Math.Max(0, _partIndex),
                PartCount = _partCount,
            };
        }
    }
}
