using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;

namespace PrimeVideoPlayer;

/// <summary>DVR backup files. VLC cannot read them, so ffmpeg rewraps them (the picture is copied, not re-encoded).</summary>
public static class Recordings
{
    public static string Ffmpeg { get; set; } = Path.Combine(AppContext.BaseDirectory, "engine", "ffmpeg.exe");
    public static readonly string[] DvrKinds = { ".dav", ".264", ".h264", ".265", ".h265", ".hevc", ".ifv" };
    public static readonly string[] Kinds = DvrKinds.Concat(new[] { ".mp4", ".mkv", ".avi", ".mov", ".ts", ".m2ts", ".mpg", ".mpeg", ".ps", ".vob", ".flv", ".wmv", ".webm", ".asf", ".3gp",
        ".m4v", ".mts", ".m2v", ".mpe", ".ogv", ".mxf", ".dv", ".rm", ".rmvb", ".divx", ".f4v", ".qt", ".3g2", ".amv" }).ToArray();
    public static readonly string[] AudioKinds = { ".mp3", ".aac", ".m4a", ".flac", ".wav", ".ogg", ".opus", ".wma", ".ac3", ".aiff", ".mka" };

    public static bool IsDvr(string path) => DvrKinds.Contains(Path.GetExtension(path).ToLowerInvariant());
    public static bool IsAudio(string path) => AudioKinds.Contains(Path.GetExtension(path).ToLowerInvariant());
    public static bool IsMedia(string path) => IsVideo(path) || IsAudio(path);
    public static bool IsVideo(string path) => Kinds.Contains(Path.GetExtension(path).ToLowerInvariant());

    private static async Task<(bool Ok, string Error)> RunAsync(IEnumerable<string> args, CancellationToken stop)
    {
        var info = new ProcessStartInfo(Ffmpeg) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true, RedirectStandardInput = true };
        foreach (var a in new[] { "-hide_banner", "-loglevel", "error", "-y" }.Concat(args)) info.ArgumentList.Add(a);
        using var p = Process.Start(info)!;
        p.StandardInput.Close();
        using var kill = stop.Register(() => { try { p.Kill(); } catch (InvalidOperationException) { } });
        var error = new StringBuilder();
        string? line;
        while ((line = await p.StandardError.ReadLineAsync()) != null) if (error.Length < 2000) error.AppendLine(line);
        await p.WaitForExitAsync();
        stop.ThrowIfCancellationRequested();
        return (p.ExitCode == 0, error.ToString().Trim());
    }

    /// <summary>
    /// Writes the recording as an ordinary video file (.mp4 or .mkv), optionally only the part between two times.
    /// Sound that the target cannot hold is converted; the picture is always copied.
    /// </summary>
    public static async Task<(bool Ok, string Error)> ConvertAsync(string source, string target, TimeSpan? from = null, TimeSpan? to = null, CancellationToken stop = default)
    {
        var args = new List<string> { "-fflags", "+genpts" };
        if (Path.GetExtension(source).Equals(".dav", StringComparison.OrdinalIgnoreCase)) args.AddRange(new[] { "-f", "dhav" });
        if (from is { } f) args.AddRange(new[] { "-ss", f.TotalSeconds.ToString(CultureInfo.InvariantCulture) });
        args.AddRange(new[] { "-i", source });
        if (to is { } t) args.AddRange(new[] { "-t", (t - (from ?? TimeSpan.Zero)).TotalSeconds.ToString(CultureInfo.InvariantCulture) });
        args.AddRange(new[] { "-map", "0:v:0", "-map", "0:a?", "-c:v", "copy", "-c:a", target.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase) ? "aac" : "copy", target });
        // a bare H.264/H.265 stream carries no times at all: number its pictures at the usual 25 a second
        var bare = new[] { ".264", ".h264", ".265", ".h265", ".hevc" }.Contains(Path.GetExtension(source).ToLowerInvariant());
        void Number() => args.InsertRange(args.Count - 1, new[] { "-bsf:v", "setts=ts=N/(25*TB)" });
        if (bare) Number();
        var result = await RunAsync(args, stop);
        // some DVRs name the file .dav but write a plain stream; let ffmpeg find the type itself
        if (!result.Ok && args.Contains("dhav"))
        {
            args.RemoveRange(args.IndexOf("dhav") - 1, 2);
            result = await RunAsync(args, stop);
            if (!result.Ok) { Number(); result = await RunAsync(args, stop); }
        }
        return result;
    }
}

/// <summary>Records a camera into a .ts file on its own connection, so the picture on screen is not touched.</summary>
public sealed class LiveRecorder : IDisposable
{
    private readonly Process _p;
    public string File { get; }

    public LiveRecorder(string url, string file)
    {
        File = file;
        var info = new ProcessStartInfo(Recordings.Ffmpeg) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true };
        foreach (var a in new[] { "-hide_banner", "-loglevel", "quiet", "-n" }) info.ArgumentList.Add(a);
        // a camera that goes silent ends the recording (after 15 s), so that a new one can be started
        if (url.StartsWith("rtsp://", StringComparison.OrdinalIgnoreCase)) foreach (var a in new[] { "-rtsp_flags", "prefer_tcp", "-timeout", "15000000" }) info.ArgumentList.Add(a);
        foreach (var a in new[] { "-i", url, "-map", "0:v:0", "-map", "0:a?", "-c", "copy", "-f", "mpegts", file }) info.ArgumentList.Add(a);
        _p = Process.Start(info)!;
    }

    public bool Running => !_p.HasExited;

    public void Dispose()
    {
        try
        {
            if (!_p.HasExited) { _p.StandardInput.Write('q'); _p.StandardInput.Flush(); if (!_p.WaitForExit(4000)) _p.Kill(); }
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException) { }
        _p.Dispose();
    }
}
