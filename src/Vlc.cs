using System.IO;
using System.Runtime.InteropServices;

namespace PrimeVideoPlayer;

/// <summary>The few calls of VLC's library that the player needs.</summary>
public static partial class Vlc
{
    private const string Lib = "libvlc";
    public static string Folder { get; set; } = Path.Combine(AppContext.BaseDirectory, "engine", "vlc");

    static Vlc() => NativeLibrary.SetDllImportResolver(typeof(Vlc).Assembly, (name, _, _) =>
    {
        if (name != Lib) return IntPtr.Zero;
        NativeLibrary.Load(Path.Combine(Folder, "libvlccore.dll"));
        return NativeLibrary.Load(Path.Combine(Folder, "libvlc.dll"));
    });

    /// <summary>More start options, e.g. for tests without a screen.</summary>
    public static List<string> Extra { get; } = new();
    public static bool HardwareDecoding { get; set; } = true;

    private static IntPtr _instance;
    public static IntPtr Instance
    {
        get
        {
            if (_instance != IntPtr.Zero) return _instance;
            var args = new[] { "--no-video-title-show", "--quiet", "--no-snapshot-preview", HardwareDecoding ? "--avcodec-hw=any" : "--avcodec-hw=none" }.Concat(Extra).ToArray();
            _instance = libvlc_new(args.Length, args);
            return _instance != IntPtr.Zero ? _instance : throw new InvalidOperationException("The video engine could not start.");
        }
    }

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] private static extern IntPtr libvlc_new(int argc, [MarshalAs(UnmanagedType.LPArray, ArraySubType = UnmanagedType.LPStr)] string[] argv);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] public static extern IntPtr libvlc_media_new_path(IntPtr vlc, [MarshalAs(UnmanagedType.LPUTF8Str)] string path);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] public static extern IntPtr libvlc_media_new_location(IntPtr vlc, [MarshalAs(UnmanagedType.LPUTF8Str)] string url);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] public static extern void libvlc_media_add_option(IntPtr media, [MarshalAs(UnmanagedType.LPUTF8Str)] string option);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] public static extern void libvlc_media_release(IntPtr media);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] public static extern IntPtr libvlc_media_player_new(IntPtr vlc);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] public static extern void libvlc_media_player_release(IntPtr p);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] public static extern void libvlc_media_player_set_media(IntPtr p, IntPtr media);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] public static extern void libvlc_media_player_set_hwnd(IntPtr p, IntPtr hwnd);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] public static extern int libvlc_media_player_play(IntPtr p);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] public static extern void libvlc_media_player_set_pause(IntPtr p, int pause);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] public static extern void libvlc_media_player_stop(IntPtr p);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] public static extern int libvlc_media_player_get_state(IntPtr p);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] public static extern long libvlc_media_player_get_time(IntPtr p);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] public static extern void libvlc_media_player_set_time(IntPtr p, long ms);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] public static extern long libvlc_media_player_get_length(IntPtr p);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] public static extern int libvlc_media_player_set_rate(IntPtr p, float rate);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] public static extern void libvlc_media_player_next_frame(IntPtr p);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] public static extern int libvlc_audio_set_volume(IntPtr p, int volume);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] public static extern void libvlc_audio_set_mute(IntPtr p, int mute);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] public static extern void libvlc_video_set_mouse_input(IntPtr p, uint on);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] public static extern void libvlc_video_set_key_input(IntPtr p, uint on);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] public static extern int libvlc_video_get_size(IntPtr p, uint num, out uint width, out uint height);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] public static extern int libvlc_video_take_snapshot(IntPtr p, uint num, [MarshalAs(UnmanagedType.LPUTF8Str)] string file, uint width, uint height);
}

public enum PlayState { Idle, Opening, Buffering, Playing, Paused, Stopped, Ended, Error }

/// <summary>One picture on screen: a file or a camera.</summary>
public sealed partial class Player : IDisposable
{
    private IntPtr _p;
    public Player(IntPtr window)
    {
        _p = Vlc.libvlc_media_player_new(Vlc.Instance);
        if (window != IntPtr.Zero) Vlc.libvlc_media_player_set_hwnd(_p, window);
        Vlc.libvlc_video_set_mouse_input(_p, 0); Vlc.libvlc_video_set_key_input(_p, 0);
    }

    public void Play(string source, params string[] options)
    {
        Stop();
        var media = source.Contains("://") ? Vlc.libvlc_media_new_location(Vlc.Instance, source) : Vlc.libvlc_media_new_path(Vlc.Instance, source);
        foreach (var o in options) Vlc.libvlc_media_add_option(media, o);
        Vlc.libvlc_media_player_set_media(_p, media);
        Vlc.libvlc_media_release(media);
        Vlc.libvlc_media_player_play(_p);
    }

    public void Resume() => Vlc.libvlc_media_player_play(_p);
    public void Pause(bool pause) => Vlc.libvlc_media_player_set_pause(_p, pause ? 1 : 0);
    public void Stop() => Vlc.libvlc_media_player_stop(_p);
    public PlayState State => (PlayState)Vlc.libvlc_media_player_get_state(_p);
    public long Time { get => Vlc.libvlc_media_player_get_time(_p); set => Vlc.libvlc_media_player_set_time(_p, value); }
    public long Length => Vlc.libvlc_media_player_get_length(_p);
    public float Rate { set => Vlc.libvlc_media_player_set_rate(_p, value); }
    public int Volume { set => Vlc.libvlc_audio_set_volume(_p, value); }
    public bool Mute { set => Vlc.libvlc_audio_set_mute(_p, value ? 1 : 0); }
    public void NextFrame() => Vlc.libvlc_media_player_next_frame(_p);
    public (uint W, uint H) Size => Vlc.libvlc_video_get_size(_p, 0, out var w, out var h) == 0 ? (w, h) : (0, 0);
    public bool Snapshot(string file) => Vlc.libvlc_video_take_snapshot(_p, 0, file, 0, 0) == 0;
    public void Dispose() { if (_p == IntPtr.Zero) return; Stop(); Vlc.libvlc_media_player_release(_p); _p = IntPtr.Zero; }
}
