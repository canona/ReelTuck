using System.Text.Json;
using System.Text.Json.Serialization;

namespace ReelTuck.Core;

public sealed class AppSettings
{
    /// <summary>null = dùng thư mục Tải về (Downloads) của user hiện tại.</summary>
    public string? DownloadFolder { get; set; }
    public VideoQuality DefaultQuality { get; set; } = VideoQuality.Best;
    public AppTheme Theme { get; set; } = AppTheme.System;
    public bool HasSeenWelcome { get; set; }

    public string ResolveDownloadFolder() =>
        string.IsNullOrWhiteSpace(DownloadFolder) ? KnownFolders.Downloads : DownloadFolder;
}

public sealed class HistoryEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset Time { get; set; } = DateTimeOffset.Now;
    public string Url { get; set; } = "";
    public VideoPlatform Platform { get; set; }
    public VideoQuality Quality { get; set; }
    public bool Success { get; set; }
    public string? Title { get; set; }
    public string? FilePath { get; set; }
    public string Folder { get; set; } = "";
    public long? SizeBytes { get; set; }
    public ErrorKind Error { get; set; }
    public string? ErrorMessage { get; set; }
}

/// <summary>Đọc/ghi JSON an toàn: ghi file tạm rồi đổi tên; file hỏng được đổi thành .bak.</summary>
internal static class JsonFile
{
    public static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static T? Load<T>(string path) where T : class
    {
        if (!File.Exists(path)) return null;
        try
        {
            return JsonSerializer.Deserialize<T>(File.ReadAllText(path), Options);
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            try { File.Copy(path, path + ".bak", overwrite: true); } catch (IOException) { }
            return null;
        }
        catch (IOException)
        {
            return null;
        }
    }

    public static void Save<T>(string path, T value)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(value, Options));
        File.Move(tmp, path, overwrite: true);
    }
}

public sealed class SettingsStore
{
    public static string DefaultDir { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ReelTuck");

    private readonly string _path;

    public SettingsStore(string? dir = null)
    {
        _path = Path.Combine(dir ?? DefaultDir, "settings.json");
        Current = JsonFile.Load<AppSettings>(_path) ?? new AppSettings();
    }

    public AppSettings Current { get; }

    public void Save()
    {
        try { JsonFile.Save(_path, Current); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }
}

public sealed class HistoryStore
{
    public const int MaxEntries = 300;
    private readonly string _path;
    private readonly List<HistoryEntry> _items;

    public HistoryStore(string? dir = null)
    {
        _path = Path.Combine(dir ?? SettingsStore.DefaultDir, "history.json");
        _items = JsonFile.Load<List<HistoryEntry>>(_path) ?? [];
    }

    public event EventHandler? Changed;

    public IReadOnlyList<HistoryEntry> Items => _items;

    public void Add(HistoryEntry entry)
    {
        _items.Insert(0, entry);
        if (_items.Count > MaxEntries) _items.RemoveRange(MaxEntries, _items.Count - MaxEntries);
        Persist();
    }

    public void Remove(Guid id)
    {
        if (_items.RemoveAll(e => e.Id == id) > 0) Persist();
    }

    public void Clear()
    {
        _items.Clear();
        Persist();
    }

    private void Persist()
    {
        try { JsonFile.Save(_path, _items); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
