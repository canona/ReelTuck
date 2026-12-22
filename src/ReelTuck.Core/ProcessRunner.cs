using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;

namespace ReelTuck.Core;

/// <summary>
/// Chạy tiến trình ngoài, đọc stdout/stderr theo từng dòng (UTF-8), hủy được.
/// Mỗi tiến trình nằm trong 1 <see cref="ProcessJob"/> riêng nên khi hủy hoặc khi app thoát,
/// cả cây tiến trình con (yt-dlp và ffmpeg) đều bị kết thúc.
/// </summary>
public static class ProcessRunner
{
    private static readonly ConcurrentDictionary<ProcessJob, byte> ActiveJobs = new();

    public static Task<int> RunAsync(
        string exe,
        IEnumerable<string> args,
        Action<string>? onLine,
        CancellationToken ct,
        IReadOnlyDictionary<string, string>? environment = null) =>
        RunAsync(exe, args, onLine, ct, environment, onStarted: null);

    internal static async Task<int> RunAsync(
        string exe,
        IEnumerable<string> args,
        Action<string>? onLine,
        CancellationToken ct,
        IReadOnlyDictionary<string, string>? environment,
        Action<ProcessJob>? onStarted)
    {
        ct.ThrowIfCancellationRequested();

        var psi = new ProcessStartInfo(exe)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = true, // không để tiến trình con chờ nhập liệu
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        psi.Environment["PYTHONIOENCODING"] = "utf-8";
        psi.Environment["PYTHONUTF8"] = "1";
        if (environment != null)
            foreach (var (k, v) in environment) psi.Environment[k] = v;
        foreach (var a in args) psi.ArgumentList.Add(a);

        using var job = new ProcessJob();
        ActiveJobs[job] = 0;
        using var p = new Process { StartInfo = psi };
        p.OutputDataReceived += (_, e) => { if (e.Data != null) onLine?.Invoke(e.Data); };
        p.ErrorDataReceived += (_, e) => { if (e.Data != null) onLine?.Invoke(e.Data); };

        try
        {
            p.Start();
            job.TryAdd(p);
            p.StandardInput.Close();
            p.BeginOutputReadLine();
            p.BeginErrorReadLine();
            onStarted?.Invoke(job);

            try
            {
                await p.WaitForExitAsync(ct).ConfigureAwait(false);
                return p.ExitCode;
            }
            catch (OperationCanceledException)
            {
                job.Terminate();
                try { p.Kill(entireProcessTree: true); } catch (InvalidOperationException) { } catch (System.ComponentModel.Win32Exception) { }
                throw;
            }
        }
        finally
        {
            ActiveJobs.TryRemove(job, out _);
        }
    }

    /// <summary>Kết thúc mọi tiến trình đang chạy (gọi khi đóng ứng dụng).</summary>
    public static void TerminateAll()
    {
        foreach (var job in ActiveJobs.Keys)
        {
            try { job.Terminate(); } catch (ObjectDisposedException) { }
        }
    }

    public static int ActiveCount => ActiveJobs.Count;

    /// <summary>Chạy lệnh ngắn và lấy toàn bộ output (dùng cho kiểm tra phiên bản). Lỗi → null.</summary>
    /// <param name="anyExitCode">Nhận output kể cả khi mã thoát khác 0 (vd "qjs -h" thoát với mã 1).</param>
    public static async Task<IReadOnlyList<string>?> CaptureAsync(
        string exe, IEnumerable<string> args, TimeSpan timeout, CancellationToken ct = default, bool anyExitCode = false)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(timeout);
        var lines = new ConcurrentQueue<string>();
        try
        {
            var code = await RunAsync(exe, args, l => lines.Enqueue(l), cts.Token).ConfigureAwait(false);
            return code == 0 || anyExitCode ? lines.ToArray() : null;
        }
        catch (Exception ex) when (ex is OperationCanceledException or System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            ct.ThrowIfCancellationRequested();
            return null;
        }
    }
}
