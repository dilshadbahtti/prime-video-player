using System.Diagnostics;
using System.IO;
using PrimeVideoPlayer;
using Xunit;

public sealed class PlayerTests : IDisposable
{
    private static readonly string Engine = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\engine"));
    private readonly string _dir = Directory.CreateTempSubdirectory("pvp-test").FullName;
    private string At(string n) => Path.Combine(_dir, n);
    public void Dispose() { try { Directory.Delete(_dir, true); } catch (IOException) { } }

    static PlayerTests()
    {
        Recordings.Ffmpeg = Path.Combine(Engine, "ffmpeg.exe");
        Vlc.Folder = Path.Combine(Engine, "vlc");
        Vlc.Extra.AddRange(new[] { "--vout=dummy", "--aout=dummy" });   // no window, no sound in tests
    }

    private void Make(params string[] args)
    {
        var info = new ProcessStartInfo(Recordings.Ffmpeg) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true };
        foreach (var a in new[] { "-hide_banner", "-loglevel", "error", "-y" }.Concat(args)) info.ArgumentList.Add(a);
        using var p = Process.Start(info)!;
        var err = p.StandardError.ReadToEnd(); p.WaitForExit();
        Assert.True(p.ExitCode == 0, err);
    }

    private void Source(string file, string size, string codec, int seconds, params string[] more) =>
        Make(new[] { "-f", "lavfi", "-i", $"testsrc=size={size}:rate=25", "-t", seconds.ToString(), "-c:v", codec, "-pix_fmt", "yuv420p", "-preset", "ultrafast" }.Concat(more).Append(file).ToArray());

    /// <summary>Wraps a raw H.264/H.265 stream the way Dahua's .dav does: one "DHAV ... dhav" block per picture.</summary>
    private static void Dav(string raw, string dav, byte codec, byte[] delimiter)
    {
        var data = File.ReadAllBytes(raw);
        var starts = new List<int>();
        for (var i = 0; i + delimiter.Length < data.Length; i++) if (data.AsSpan(i, delimiter.Length).SequenceEqual(delimiter)) starts.Add(i);
        using var w = new BinaryWriter(File.Create(dav));
        for (var n = 0; n < starts.Count; n++)
        {
            var frame = data[starts[n]..(n + 1 < starts.Count ? starts[n + 1] : data.Length)];
            var extra = new byte[] { 0x81, 0, codec, 25 };
            var total = 24 + extra.Length + frame.Length + 8;
            var seconds = n / 25;
            w.Write("DHAV"u8); w.Write((byte)(n % 25 == 0 ? 0xFD : 0xFC)); w.Write((byte)0); w.Write((byte)0); w.Write((byte)0);
            w.Write(n); w.Write(total);
            w.Write((uint)(seconds % 60 | 0 << 6 | 9 << 12 | 1 << 17 | 1 << 22 | 26 << 26));
            w.Write((ushort)(n * 40 % 65536)); w.Write((byte)extra.Length); w.Write((byte)0);
            w.Write(extra); w.Write(frame); w.Write("dhav"u8); w.Write(total);
        }
    }

    private static async Task<bool> Until(Func<bool> what, int seconds = 15)
    {
        for (var i = 0; i < seconds * 10; i++) { if (what()) return true; await Task.Delay(100); }
        return false;
    }

    private static async Task Plays(string source, uint width, params string[] options)
    {
        var p = new Player(IntPtr.Zero);
        p.Play(source, options);
        Assert.True(await Until(() => p.State == PlayState.Playing && p.Time > 400), $"not playing: {p.State} {p.Time}");
        Assert.True(await Until(() => p.Size.W == width), $"width {p.Size.W}");
        // stopping VLC without a window can crash the test host, so test players are left running; the real app is checked with its window
    }

    [Theory]
    [InlineData("libx264", 0x8, "h264")]
    [InlineData("libx265", 0xC, "hevc")]
    public async Task A_dahua_dav_converts_and_plays(string encoder, byte codec, string format)
    {
        var raw = At("raw." + format);
        Source(raw, "640x360", encoder, 4, "-bsf:v", format + "_metadata=aud=insert", "-bf", "0", "-f", format);
        Dav(raw, At("cam.dav"), codec, codec == 0x8 ? new byte[] { 0, 0, 0, 1, 9 } : new byte[] { 0, 0, 0, 1, 0x46 });
        var (ok, error) = await Recordings.ConvertAsync(At("cam.dav"), At("cam.mkv"));
        Assert.True(ok, error);
        await Plays(At("cam.mkv"), 640);
        var cut = await Recordings.ConvertAsync(At("cam.dav"), At("cut.mp4"), TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(3));
        Assert.True(cut.Ok, cut.Error);
        await Plays(At("cut.mp4"), 640);
    }

    [Fact]
    public async Task Raw_dvr_streams_and_ordinary_files_play()
    {
        Source(At("a.h264"), "1280x720", "libx264", 3, "-f", "h264");
        Assert.True((await Recordings.ConvertAsync(At("a.h264"), At("a.mkv"))).Ok);
        await Plays(At("a.mkv"), 1280);
        Source(At("c.h265"), "640x360", "libx265", 3, "-f", "hevc");
        var bare = await Recordings.ConvertAsync(At("c.h265"), At("c.mkv"));
        Assert.True(bare.Ok, bare.Error);
        await Plays(At("c.mkv"), 640);
        Assert.True((await Recordings.ConvertAsync(At("c.h265"), At("c.mp4"))).Ok);
        Source(At("b.mp4"), "1920x1080", "libx264", 3);
        await Plays(At("b.mp4"), 1920);
        File.WriteAllText(At("junk.dav"), new string('x', 5000));
        Assert.False((await Recordings.ConvertAsync(At("junk.dav"), At("junk.mkv"))).Ok);
    }

    [Fact]
    public async Task An_8k_video_plays()
    {
        Source(At("8k.mp4"), "7680x4320", "libx265", 2);
        await Plays(At("8k.mp4"), 7680);
    }

    [Fact]
    public async Task A_live_rtsp_camera_plays_and_records()
    {
        Source(At("cam.ts"), "640x360", "libx264", 30, "-g", "25");
        var info = new ProcessStartInfo(@"C:\Program Files\VideoLAN\VLC\vlc.exe") { UseShellExecute = false };
        foreach (var a in new[] { "-I", "dummy", "--dummy-quiet", At("cam.ts"), "--sout", "#rtp{sdp=rtsp://127.0.0.1:8599/cam}", "--sout-keep" }) info.ArgumentList.Add(a);
        using var server = Process.Start(info)!;
        try
        {
            await Task.Delay(3000);
            await Plays("rtsp://127.0.0.1:8599/cam", 640, ":rtsp-tcp");
            using (var recorder = new LiveRecorder("rtsp://127.0.0.1:8599/cam", At("rec.ts")))
            {
                await Task.Delay(6000);
                Assert.True(recorder.Running, "recorder stopped");
            }
            Assert.True(new FileInfo(At("rec.ts")).Length > 1000, "nothing recorded");
            await Plays(At("rec.ts"), 640);
        }
        finally { server.Kill(); server.WaitForExit(); }
    }

    [Fact]
    public void Playlists_and_remembered_places()
    {
        File.WriteAllText(At("a.mp4"), "x");
        Settings.SaveList(At("list.m3u8"), new[] { At("a.mp4"), At("missing.mp4") });
        Assert.Equal(new[] { At("a.mp4") }, Settings.ReadList(At("list.m3u8")));
        Settings.File = At("settings.json");
        var s = new Settings();
        for (var i = 0; i < 20; i++) s.Opened("file" + i);
        s.Opened("FILE5");
        Assert.Equal(12, s.Recent.Count); Assert.Equal("FILE5", s.Recent[0]);
        s.Left("long", 60_000, 600_000); s.Left("short", 60_000, 90_000);
        s.Save();
        var back = Settings.Load();
        Assert.Equal(60_000, back.Positions["LONG"]); Assert.False(back.Positions.ContainsKey("short"));
    }

    [Fact]
    public async Task Tracks_effects_and_equalizer_work_on_a_playing_video()
    {
        Make("-f", "lavfi", "-i", "testsrc=size=640x360:rate=25", "-f", "lavfi", "-i", "sine=frequency=440", "-f", "lavfi", "-i", "sine=frequency=880",
            "-t", "4", "-map", "0", "-map", "1", "-map", "2", "-c:v", "libx264", "-preset", "ultrafast", "-c:a", "aac", At("two.mkv"));
        var p = new Player(IntPtr.Zero);
        p.Play(At("two.mkv"));
        Assert.True(await Until(() => p.State == PlayState.Playing && p.Time > 500));
        var audio = p.Tracks(TrackKind.Audio).Where(t => t.Id >= 0).ToList();
        Assert.Equal(2, audio.Count);
        p.SetTrack(TrackKind.Audio, audio[1].Id);
        Assert.True(await Until(() => p.Track(TrackKind.Audio) == audio[1].Id));
        Assert.True(Vlc.EqualizerPresets().Count > 5);
        p.Use(new Effects { Equalizer = true, Bands = Vlc.Preset(3).Bands, Adjust = true, Brightness = 1.2f, Aspect = "4:3", AudioDelayMs = 100 });
        Assert.True(await Until(() => p.Time > 1500));
    }

    [Fact]
    public void Dvr_addresses_and_saved_password()
    {
        var d = new Device { Host = "192.168.1.108", User = "admin", Brand = Brand.Dahua };
        d.SetPassword("p@ss:1");
        Assert.DoesNotContain("p@ss", d.Secret);
        Assert.Equal("p@ss:1", d.Password());
        Assert.Equal("rtsp://admin:p%40ss%3A1@192.168.1.108:554/cam/realmonitor?channel=2&subtype=1", d.Live(2, true));
        Assert.Contains("/cam/playback?channel=1&starttime=2026_12_23_09_00_00&endtime=2026_12_23_10_30_00", d.Recorded(1, new(2026, 12, 23, 9, 0, 0), new(2026, 12, 23, 10, 30, 0)));
        d.Brand = Brand.Hikvision;
        Assert.EndsWith("/Streaming/Channels/301", d.Live(3, false));
        Assert.Contains("starttime=20261223T090000Z", d.Recorded(1, new(2026, 12, 23, 9, 0, 0), new(2026, 12, 23, 10, 0, 0)));
    }
}
