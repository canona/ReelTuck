using System.Globalization;
using System.Text.RegularExpressions;

namespace ReelTuck.Core;

public enum YtDlpLineKind
{
    Other,
    Extracting,
    FormatsSelected,
    Destination,
    Progress,
    AlreadyDownloaded,
    Merging,
    ExtractAudio,
    Fixup,
    DeletingOriginal,
    Warning,
    Error,
}

public sealed record YtDlpLine(YtDlpLineKind Kind, string Text)
{
    public string? Path { get; init; }
    public string? VideoId { get; init; }
    public int? FormatCount { get; init; }
    public double? Percent { get; init; }
    public long? TotalBytes { get; init; }
    public long? DownloadedBytes { get; init; }
    public bool IsEstimate { get; init; }
    public double? SpeedBytesPerSecond { get; init; }
    public TimeSpan? Eta { get; init; }
    public bool IsFinished { get; init; }
    public string? Message { get; init; }
}

/// <summary>Phân tích từng dòng output của yt-dlp (chạy với --newline). Hàm thuần, không trạng thái.</summary>
public static class YtDlpOutputParser
{
    private const RegexOptions Opt = RegexOptions.Compiled | RegexOptions.CultureInvariant;
    private const string Size = @"\d+(?:\.\d+)?\s?[KMGTP]?i?B";
    private const string Speed = $@"(?:(?<speed>{Size})/s|Unknown(?: B/s| speed)?|N/A)";

    private static readonly Regex Ansi = new(@"\x1B\[[0-9;?]*[A-Za-z]", Opt);

    // [download]  45.3% of ~  10.00MiB at    2.00MiB/s ETA 00:05 (frag 3/10)
    // [download] 100% of   10.00MiB in 00:00:05 at 2.00MiB/s
    private static readonly Regex ProgressRx = new(
        $@"^\[download\]\s+(?<pct>\d+(?:\.\d+)?)%" +
        $@"(?:\s+of\s+(?<est>~)?\s*(?:(?<total>{Size})|Unknown(?: total size)?|N/A))?" +
        @"(?:\s+in\s+(?<elapsed>\d+(?::\d+)+))?" +
        $@"(?:\s+at\s+{Speed})?" +
        @"(?:\s+ETA\s+(?:(?<eta>\d+(?::\d+)+)|Unknown(?: ETA)?|N/A))?", Opt);

    // [download]    1.00MiB at  500.00KiB/s (00:00:02)   — khi không biết tổng dung lượng
    private static readonly Regex UnknownTotalRx = new($@"^\[download\]\s+(?<done>{Size})\s+at\s+{Speed}", Opt);

    private static readonly Regex DestinationRx = new(@"^\[download\] Destination: (?<p>.+)$", Opt);
    private static readonly Regex AlreadyRx = new(@"^\[download\] (?<p>.+?) has already been downloaded(?: and merged)?$", Opt);
    private static readonly Regex MergerRx = new(@"^\[Merger\] Merging formats into ""(?<p>.+)""$", Opt);
    private static readonly Regex ExtractAudioRx = new(@"^\[ExtractAudio\] Destination: (?<p>.+)$", Opt);
    private static readonly Regex ExtractAudioSkipRx = new(@"^\[ExtractAudio\] Not converting audio (?<p>.+?); file is already in target format", Opt);
    private static readonly Regex DeletingRx = new(@"^Deleting original file (?<p>.+?)(?: \(pass -k to keep\))?$", Opt);
    private static readonly Regex FormatsRx = new(@"^\[info\] (?<id>[^:\s]+): Downloading \d+ format\(s\): (?<f>\S+)", Opt);
    private static readonly Regex FixupRx = new(@"^\[(?:Fixup\w*|VideoRemuxer|VideoConvertor|Metadata|MoveFiles)\]", Opt);
    private static readonly Regex ErrorRx = new(@"^ERROR:\s*(?<m>.*)$", Opt);
    private static readonly Regex WarningRx = new(@"^WARNING:\s*(?<m>.*)$", Opt);
    private static readonly Regex ExtractorRx = new(@"^\[(?<ie>[\w:.-]+)\] (?:(?<id>[^:\s]+): )?", Opt);
    private static readonly Regex SizeRx = new(@"^(?<n>\d+(?:\.\d+)?)\s?(?<u>[KMGTP]?)(?<i>i?)B$", Opt);

    public static YtDlpLine ParseLine(string raw)
    {
        var text = Ansi.Replace(raw ?? "", "").TrimEnd('\r', '\n');
        Match m;

        if (text.StartsWith("[download]", StringComparison.Ordinal))
        {
            if ((m = ProgressRx.Match(text)).Success)
            {
                var pct = double.Parse(m.Groups["pct"].Value, CultureInfo.InvariantCulture);
                var total = m.Groups["total"].Success ? ParseSize(m.Groups["total"].Value) : null;
                return new YtDlpLine(YtDlpLineKind.Progress, text)
                {
                    Percent = Math.Clamp(pct, 0, 100),
                    TotalBytes = total,
                    DownloadedBytes = total is { } t ? (long)(t * pct / 100) : null,
                    IsEstimate = m.Groups["est"].Success,
                    SpeedBytesPerSecond = m.Groups["speed"].Success ? ParseSize(m.Groups["speed"].Value) : null,
                    Eta = m.Groups["eta"].Success ? ParseDuration(m.Groups["eta"].Value) : null,
                    IsFinished = m.Groups["elapsed"].Success || pct >= 100,
                };
            }
            if ((m = UnknownTotalRx.Match(text)).Success)
            {
                return new YtDlpLine(YtDlpLineKind.Progress, text)
                {
                    DownloadedBytes = ParseSize(m.Groups["done"].Value),
                    SpeedBytesPerSecond = m.Groups["speed"].Success ? ParseSize(m.Groups["speed"].Value) : null,
                };
            }
            if ((m = DestinationRx.Match(text)).Success)
                return new YtDlpLine(YtDlpLineKind.Destination, text) { Path = m.Groups["p"].Value.Trim() };
            if ((m = AlreadyRx.Match(text)).Success)
                return new YtDlpLine(YtDlpLineKind.AlreadyDownloaded, text) { Path = m.Groups["p"].Value.Trim() };
            return new YtDlpLine(YtDlpLineKind.Other, text);
        }

        if ((m = MergerRx.Match(text)).Success)
            return new YtDlpLine(YtDlpLineKind.Merging, text) { Path = m.Groups["p"].Value };
        if ((m = ExtractAudioRx.Match(text)).Success)
            return new YtDlpLine(YtDlpLineKind.ExtractAudio, text) { Path = m.Groups["p"].Value.Trim() };
        if ((m = ExtractAudioSkipRx.Match(text)).Success)
            return new YtDlpLine(YtDlpLineKind.ExtractAudio, text) { Path = m.Groups["p"].Value.Trim() };
        if ((m = DeletingRx.Match(text)).Success)
            return new YtDlpLine(YtDlpLineKind.DeletingOriginal, text) { Path = m.Groups["p"].Value.Trim() };
        if ((m = FormatsRx.Match(text)).Success)
            return new YtDlpLine(YtDlpLineKind.FormatsSelected, text)
            {
                VideoId = m.Groups["id"].Value,
                FormatCount = m.Groups["f"].Value.Split('+', StringSplitOptions.RemoveEmptyEntries).Length,
            };
        if (FixupRx.IsMatch(text))
            return new YtDlpLine(YtDlpLineKind.Fixup, text);
        if ((m = ErrorRx.Match(text)).Success)
            return new YtDlpLine(YtDlpLineKind.Error, text) { Message = m.Groups["m"].Value.Trim() };
        if ((m = WarningRx.Match(text)).Success)
            return new YtDlpLine(YtDlpLineKind.Warning, text) { Message = m.Groups["m"].Value.Trim() };
        if ((m = ExtractorRx.Match(text)).Success)
            return new YtDlpLine(YtDlpLineKind.Extracting, text) { VideoId = m.Groups["id"].Success ? m.Groups["id"].Value : null };

        return new YtDlpLine(YtDlpLineKind.Other, text);
    }

    /// <summary>"10.00MiB" → 10485760; "2.5MB" → 2500000.</summary>
    public static long? ParseSize(string s)
    {
        var m = SizeRx.Match(s.Trim());
        if (!m.Success) return null;
        var n = double.Parse(m.Groups["n"].Value, CultureInfo.InvariantCulture);
        var u = m.Groups["u"].Value;
        var power = u.Length == 0 ? 0 : "KMGTP".IndexOf(u, StringComparison.Ordinal) + 1;
        var unit = m.Groups["i"].Value.Length > 0 ? 1024d : 1000d;
        return (long)Math.Round(n * Math.Pow(unit, power));
    }

    /// <summary>"00:05" → 5s; "01:02:03" → 1h2m3s; "1:00:00:00" → 1 ngày.</summary>
    public static TimeSpan? ParseDuration(string s)
    {
        var parts = s.Split(':');
        long seconds = 0;
        long[] factors = [1, 60, 3600, 86400];
        for (int i = 0; i < parts.Length; i++)
        {
            if (i >= factors.Length || !long.TryParse(parts[^(i + 1)], NumberStyles.None, CultureInfo.InvariantCulture, out var v))
                return null;
            seconds += v * factors[i];
        }
        return TimeSpan.FromSeconds(seconds);
    }
}
