using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace ReelTuck.Core;

/// <summary>
/// Làm sạch tên file cho Windows nhưng vẫn giữ tiêu đề dễ đọc (giữ tiếng Việt có dấu):
/// bỏ emoji/ký tự điều khiển, thay ký tự cấm, rút gọn tên quá dài, tránh tên dành riêng (CON, NUL...).
/// </summary>
public static class FileNameSanitizer
{
    public const int DefaultMaxLength = 180;

    private static readonly Regex IdSuffix = new(@"\s*(?<id>\[[^\[\]]{1,64}\])$", RegexOptions.Compiled);
    private static readonly Regex FormatSuffix = new(@"\.f\d+[\w-]*$", RegexOptions.Compiled);
    private static readonly Regex SafeExtension = new(@"^\.[A-Za-z0-9]{1,5}$", RegexOptions.Compiled);
    private static readonly Regex Spaces = new(@"\s+", RegexOptions.Compiled);
    private static readonly Regex DashRuns = new(@"\s*-(?:\s*-)+\s*|\s+-\s+", RegexOptions.Compiled);

    private static readonly HashSet<string> Reserved = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
    };

    /// <summary>Làm sạch cả tên file "Tiêu đề [id].mp4": giữ nguyên hậu tố [id] và phần mở rộng.</summary>
    public static string CleanFileName(string fileName, int maxLength = DefaultMaxLength)
    {
        var ext = Path.GetExtension(fileName);
        if (!SafeExtension.IsMatch(ext)) ext = "";
        var stem = fileName[..^ext.Length];

        var id = "";
        var m = IdSuffix.Match(stem);
        if (m.Success)
        {
            id = " [" + StripInvalid(m.Groups["id"].Value[1..^1]) + "]";
            stem = stem[..m.Index];
        }

        var budget = Math.Max(10, maxLength - id.Length - ext.Length);
        var title = Truncate(CleanTitle(stem), budget);
        if (title.Length == 0) title = "video";
        if (Reserved.Contains(title)) title = "_" + title;

        return title + id + ext;
    }

    /// <summary>Làm sạch phần tiêu đề (không có phần mở rộng).</summary>
    public static string CleanTitle(string title)
    {
        var sb = new StringBuilder(title.Length);
        foreach (var rune in title.Normalize(NormalizationForm.FormC).EnumerateRunes())
        {
            switch (rune.Value)
            {
                // Ký tự cấm trên Windows và các bản "fullwidth" mà yt-dlp dùng để thay thế chúng
                case '|' or '｜' or ':' or '：' or '/' or '／' or '\\' or '＼' or '⧸' or '⧹':
                    sb.Append(" - ");
                    continue;
                case '"' or '＂' or '“' or '”':
                    sb.Append('\'');
                    continue;
                case '?' or '？' or '*' or '＊' or '<' or '＜' or '>' or '＞':
                    continue;
            }
            if (Rune.IsWhiteSpace(rune) || IsRemovable(rune)) sb.Append(' ');
            else sb.Append(rune.ToString());
        }

        var s = Spaces.Replace(sb.ToString(), " ");
        s = DashRuns.Replace(s, " - ");
        return s.Trim(' ', '.', '-', '_');
    }

    /// <summary>Lấy lại tiêu đề hiển thị từ đường dẫn file do yt-dlp đặt ("Tiêu đề [id].f137.mp4").</summary>
    public static string TitleFromFileName(string path)
    {
        var name = Path.GetFileName(path.Trim().Trim('"'));
        var ext = Path.GetExtension(name);
        if (SafeExtension.IsMatch(ext)) name = name[..^ext.Length];
        name = FormatSuffix.Replace(name, "");
        name = IdSuffix.Replace(name, "");
        return name.Trim();
    }

    /// <summary>
    /// Số byte tối đa cho %(title) trong output template để toàn bộ đường dẫn (kể cả file tạm
    /// ".f137.mp4.part") không vượt giới hạn 260 ký tự của Windows.
    /// </summary>
    public static int TitleByteBudget(string folder)
    {
        const int reserve = 34; // " [" + id(≤11–20) + "].f399-1.webm.part"
        var remaining = 250 - folder.TrimEnd('\\', '/').Length - 1 - reserve;
        return Math.Clamp(remaining, 30, 150);
    }

    /// <summary>Độ dài tối đa của tên file khi đổi tên sau khi tải, theo thư mục chứa.</summary>
    public static int MaxFileNameLength(string folder) =>
        Math.Clamp(259 - folder.TrimEnd('\\', '/').Length - 1, 40, DefaultMaxLength);

    private static bool IsRemovable(Rune r)
    {
        var v = r.Value;
        if (v is >= 0xFE00 and <= 0xFE0F or 0x200B or 0x200D or 0x20E3 or 0xFEFF) return true; // selector, ZWJ...
        if (v is >= 0x1F000 and <= 0x1FAFF) return true;  // emoji, cờ, biểu tượng
        if (v is >= 0x2600 and <= 0x27BF) return true;    // ký hiệu & dingbats (☀ ✨ ❤)
        if (v is >= 0xE0000 and <= 0xE007F) return true;  // tag characters
        var cat = Rune.GetUnicodeCategory(r);
        return cat is UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.Surrogate
                   or UnicodeCategory.PrivateUse or UnicodeCategory.OtherNotAssigned
               || (cat == UnicodeCategory.OtherSymbol && v >= 0x2100);
    }

    private static string StripInvalid(string s) =>
        new(s.Where(c => !Path.GetInvalidFileNameChars().Contains(c)).ToArray());

    /// <summary>Cắt theo "ký tự hiển thị" (không cắt đôi cặp surrogate/dấu ghép), ưu tiên cắt ở khoảng trắng.</summary>
    internal static string Truncate(string s, int maxChars)
    {
        if (s.Length <= maxChars) return s;
        var sb = new StringBuilder(maxChars);
        var e = StringInfo.GetTextElementEnumerator(s);
        while (e.MoveNext())
        {
            var el = e.GetTextElement();
            if (sb.Length + el.Length > maxChars) break;
            sb.Append(el);
        }
        var cut = sb.ToString();
        var space = cut.LastIndexOf(' ');
        if (space >= maxChars * 0.6) cut = cut[..space];
        return cut.TrimEnd(' ', '.', '-', '_', ',');
    }
}
