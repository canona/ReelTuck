using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;

namespace ReelTuck.Core;

/// <summary>Định dạng số liệu thân thiện kiểu Việt Nam ("10,5 MB", "còn 2 phút 05 giây").</summary>
public static class ViFormat
{
    private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");
    private static readonly string[] Units = ["B", "KB", "MB", "GB", "TB"];

    public static string Bytes(long bytes)
    {
        double v = bytes;
        var i = 0;
        while (v >= 1024 && i < Units.Length - 1) { v /= 1024; i++; }
        return i == 0 ? $"{bytes} B" : v.ToString(v >= 100 ? "0" : "0.0", Vi) + " " + Units[i];
    }

    public static string Speed(double bytesPerSecond) => Bytes((long)bytesPerSecond) + "/s";

    public static string Eta(TimeSpan t)
    {
        if (t.TotalSeconds < 1) return "sắp xong";
        if (t.TotalMinutes < 1) return $"còn {t.Seconds} giây";
        if (t.TotalHours < 1) return $"còn {t.Minutes} phút {t.Seconds:00} giây";
        return $"còn {(int)t.TotalHours} giờ {t.Minutes:00} phút";
    }

    public static string Percent(double p) => p.ToString("0", Vi) + "%";
}

public static class VietnameseText
{
    /// <summary>Bỏ dấu + chữ thường để tìm kiếm không phân biệt dấu ("Không có tiếng" ~ "khong co tieng").</summary>
    public static string Fold(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (var c in s.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            sb.Append(c switch { 'đ' => 'd', 'Đ' => 'd', _ => char.ToLowerInvariant(c) });
        }
        return sb.ToString();
    }

    /// <summary>Mọi từ trong câu hỏi đều xuất hiện trong nội dung (đã bỏ dấu).</summary>
    public static bool MatchesAll(string haystack, string query)
    {
        var h = Fold(haystack);
        return Fold(query).Split(' ', StringSplitOptions.RemoveEmptyEntries).All(h.Contains);
    }
}

public static class KnownFolders
{
    private static readonly Guid DownloadsId = new("374DE290-123F-4565-9164-39C4925E467B");

    /// <summary>Thư mục "Tải về" thật của user hiện tại (kể cả khi đã bị dời sang ổ khác).</summary>
    public static string Downloads
    {
        get
        {
            try
            {
                if (SHGetKnownFolderPath(DownloadsId, 0, IntPtr.Zero, out var ptr) == 0)
                {
                    try { return Marshal.PtrToStringUni(ptr)!; }
                    finally { Marshal.FreeCoTaskMem(ptr); }
                }
            }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        }
    }

    [DllImport("shell32.dll")]
    private static extern int SHGetKnownFolderPath([MarshalAs(UnmanagedType.LPStruct)] Guid rfid, uint flags, IntPtr token, out IntPtr path);
}
