using System.Diagnostics;
using System.IO;
using PrimeVideoPlayer;
using Xunit;
using Xunit.Abstractions;

/// <summary>Makes a short file of each kind and checks that the engine really plays it.</summary>
public sealed class FormatTests(ITestOutputHelper output)
{
    private static readonly string Engine = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\engine"));

    private static bool Make(string file, string codecs, bool video)
    {
        var info = new ProcessStartInfo(Path.Combine(Engine, "ffmpeg.exe")) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true };
        var input = video ? "-f lavfi -i testsrc=size=640x480:rate=25 -f lavfi -i sine=frequency=440:sample_rate=48000" : "-f lavfi -i sine=frequency=440:sample_rate=48000";
        foreach (var a in ("-hide_banner -loglevel error -y " + input + " -t 4 -strict -2 " + codecs).Split(' ', StringSplitOptions.RemoveEmptyEntries).Append(file)) info.ArgumentList.Add(a);
        using var p = Process.Start(info)!;
        var err = p.StandardError.ReadToEnd(); p.WaitForExit();
        return p.ExitCode == 0;
    }

    [Fact]
    public async Task Old_and_new_formats_play()
    {
        Vlc.Folder = Path.Combine(Engine, "vlc");
        if (Vlc.Extra.Count == 0) Vlc.Extra.AddRange(new[] { "--vout=dummy", "--aout=dummy" });
        var dir = Directory.CreateTempSubdirectory("pvp-formats").FullName;
        var videos = new (string File, string Codecs)[]
        {
            ("h264.mp4", "-c:v libx264 -c:a aac"), ("h265.mp4", "-c:v libx265 -c:a aac"), ("av1.mp4", "-c:v libsvtav1 -preset 12 -c:a aac"), ("av1.webm", "-c:v libsvtav1 -preset 12 -c:a libopus"),
            ("vp9.webm", "-c:v libvpx-vp9 -deadline realtime -c:a libopus"), ("vp8.webm", "-c:v libvpx -c:a libvorbis"), ("h264.mkv", "-c:v libx264 -c:a ac3"), ("h264.mov", "-c:v libx264 -c:a aac"),
            ("prores.mov", "-c:v prores -c:a pcm_s16le"), ("h264.m4v", "-c:v libx264 -c:a aac"), ("mpeg4.avi", "-c:v mpeg4 -c:a libmp3lame"), ("xvid.avi", "-c:v libxvid -c:a libmp3lame"),
            ("mjpeg.avi", "-c:v mjpeg -c:a pcm_s16le"), ("old-msmpeg4.avi", "-c:v msmpeg4v2 -c:a mp2"), ("wmv1.wmv", "-c:v wmv1 -c:a wmav1"), ("wmv2.asf", "-c:v wmv2 -c:a wmav2"),
            ("mpeg1.mpg", "-c:v mpeg1video -c:a mp2"), ("mpeg2.mpg", "-c:v mpeg2video -c:a mp2"), ("dvd.vob", "-target pal-dvd"), ("h264.ts", "-c:v libx264 -c:a aac"), ("h264.m2ts", "-c:v libx264 -c:a ac3"),
            ("h264.mts", "-f mpegts -c:v libx264 -c:a ac3"), ("flash.flv", "-c:v flv -c:a libmp3lame -ar 44100"), ("h264.f4v", "-f mp4 -c:v libx264 -c:a aac"), ("phone.3gp", "-c:v h263 -s 352x288 -c:a aac"),
            ("theora.ogv", "-c:v libtheora -c:a libvorbis"), ("broadcast.mxf", "-c:v mpeg2video -c:a pcm_s16le"), ("camcorder.dv", "-target pal-dv"), ("real.rm", "-c:v rv10 -c:a ac3"),
            ("lossless.mkv", "-c:v ffv1 -c:a flac"), ("divx.divx", "-f avi -c:v mpeg4 -c:a libmp3lame"), ("anim.gif", "-map 0:v"),
        };
        var audio = new (string File, string Codecs)[]
        {
            ("a.mp3", "-c:a libmp3lame"), ("a.aac", "-c:a aac"), ("a.m4a", "-c:a aac"), ("a.flac", "-c:a flac"), ("a.wav", "-c:a pcm_s16le"), ("a.ogg", "-c:a libvorbis"),
            ("a.opus", "-c:a libopus"), ("a.wma", "-c:a wmav2"), ("a.ac3", "-c:a ac3"), ("a.aiff", "-c:a pcm_s16be"), ("a.mka", "-c:a flac"),
        };
        // VLC without a window can bring the test host down, so every result is written at once and a rerun goes on where it stopped
        var log = Path.Combine(Path.GetTempPath(), "pvp-formats.txt");
        var done = File.Exists(log) ? File.ReadAllLines(log).Where(l => l.Contains('=')).Select(l => l.Split('=')[0]).ToHashSet() : new HashSet<string>();
        var bad = new List<string>(); var good = 0; var skipped = new List<string>();
        foreach (var (name, codecs, video) in videos.Select(v => (v.File, v.Codecs, true)).Concat(audio.Select(a => (a.File, a.Codecs, false))))
        {
            if (done.Contains(name)) continue;
            var file = Path.Combine(dir, name);
            if (!Make(file, codecs, video)) { skipped.Add(name); File.AppendAllText(log, name + "=not-made\n"); continue; }
            var p = new Player(IntPtr.Zero);
            p.Play(file);
            var ok = false;
            for (var i = 0; i < 80 && !ok; i++) { await Task.Delay(100); ok = (p.State == PlayState.Playing && p.Time > 300 && (!video || p.Size.W > 0)) || p.State == PlayState.Ended; }
            if (ok) good++; else bad.Add($"{name} ({p.State})");
            File.AppendAllText(log, name + "=" + (ok ? "ok" : "FAILED " + p.State) + "\n");
        }
        var report = $"played {good}; failed: {string.Join(", ", bad)}; could not be made: {string.Join(", ", skipped)}";
        output.WriteLine(report);
        File.Delete(log);   // all were tried: the next run starts from the beginning
        Assert.True(bad.Count == 0, report);
    }
}
