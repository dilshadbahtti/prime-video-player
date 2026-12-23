using System.Runtime.InteropServices;

namespace PrimeVideoPlayer;

public static partial class Vlc
{
    private const CallingConvention C = CallingConvention.Cdecl;
    [StructLayout(LayoutKind.Sequential)] internal struct TrackDescription { public int Id; public IntPtr Name; public IntPtr Next; }
    [StructLayout(LayoutKind.Sequential)] internal struct OutputDevice { public IntPtr Next; public IntPtr Device; public IntPtr Description; }

    [DllImport(Lib, CallingConvention = C)] internal static extern IntPtr libvlc_audio_get_track_description(IntPtr p);
    [DllImport(Lib, CallingConvention = C)] internal static extern IntPtr libvlc_video_get_track_description(IntPtr p);
    [DllImport(Lib, CallingConvention = C)] internal static extern IntPtr libvlc_video_get_spu_description(IntPtr p);
    [DllImport(Lib, CallingConvention = C)] internal static extern void libvlc_track_description_list_release(IntPtr list);
    [DllImport(Lib, CallingConvention = C)] internal static extern int libvlc_audio_get_track(IntPtr p);
    [DllImport(Lib, CallingConvention = C)] internal static extern int libvlc_audio_set_track(IntPtr p, int id);
    [DllImport(Lib, CallingConvention = C)] internal static extern int libvlc_video_get_track(IntPtr p);
    [DllImport(Lib, CallingConvention = C)] internal static extern int libvlc_video_set_track(IntPtr p, int id);
    [DllImport(Lib, CallingConvention = C)] internal static extern int libvlc_video_get_spu(IntPtr p);
    [DllImport(Lib, CallingConvention = C)] internal static extern int libvlc_video_set_spu(IntPtr p, int id);
    [DllImport(Lib, CallingConvention = C)] internal static extern IntPtr libvlc_audio_output_device_enum(IntPtr p);
    [DllImport(Lib, CallingConvention = C)] internal static extern void libvlc_audio_output_device_list_release(IntPtr list);
    [DllImport(Lib, CallingConvention = C)] internal static extern void libvlc_audio_output_device_set(IntPtr p, IntPtr module, [MarshalAs(UnmanagedType.LPUTF8Str)] string device);
    [DllImport(Lib, CallingConvention = C)] internal static extern int libvlc_audio_set_channel(IntPtr p, int channel);
    [DllImport(Lib, CallingConvention = C)] internal static extern void libvlc_video_set_aspect_ratio(IntPtr p, [MarshalAs(UnmanagedType.LPUTF8Str)] string? ratio);
    [DllImport(Lib, CallingConvention = C)] internal static extern void libvlc_video_set_crop_geometry(IntPtr p, [MarshalAs(UnmanagedType.LPUTF8Str)] string? geometry);
    [DllImport(Lib, CallingConvention = C)] internal static extern void libvlc_video_set_scale(IntPtr p, float factor);
    [DllImport(Lib, CallingConvention = C)] internal static extern void libvlc_video_set_deinterlace(IntPtr p, [MarshalAs(UnmanagedType.LPUTF8Str)] string? mode);
    [DllImport(Lib, CallingConvention = C)] internal static extern void libvlc_video_set_adjust_int(IntPtr p, uint option, int value);
    [DllImport(Lib, CallingConvention = C)] internal static extern void libvlc_video_set_adjust_float(IntPtr p, uint option, float value);
    [DllImport(Lib, CallingConvention = C)] public static extern uint libvlc_audio_equalizer_get_preset_count();
    [DllImport(Lib, CallingConvention = C)] internal static extern IntPtr libvlc_audio_equalizer_get_preset_name(uint index);
    [DllImport(Lib, CallingConvention = C)] internal static extern IntPtr libvlc_audio_equalizer_new();
    [DllImport(Lib, CallingConvention = C)] internal static extern IntPtr libvlc_audio_equalizer_new_from_preset(uint index);
    [DllImport(Lib, CallingConvention = C)] internal static extern void libvlc_audio_equalizer_release(IntPtr eq);
    [DllImport(Lib, CallingConvention = C)] internal static extern int libvlc_audio_equalizer_set_preamp(IntPtr eq, float db);
    [DllImport(Lib, CallingConvention = C)] internal static extern int libvlc_audio_equalizer_set_amp_at_index(IntPtr eq, float db, uint band);
    [DllImport(Lib, CallingConvention = C)] internal static extern float libvlc_audio_equalizer_get_preamp(IntPtr eq);
    [DllImport(Lib, CallingConvention = C)] internal static extern float libvlc_audio_equalizer_get_amp_at_index(IntPtr eq, uint band);
    [DllImport(Lib, CallingConvention = C)] internal static extern int libvlc_media_player_set_equalizer(IntPtr p, IntPtr eq);
    [DllImport(Lib, CallingConvention = C)] internal static extern int libvlc_audio_set_delay(IntPtr p, long microseconds);
    [DllImport(Lib, CallingConvention = C)] internal static extern int libvlc_video_set_spu_delay(IntPtr p, long microseconds);
    [DllImport(Lib, CallingConvention = C)] internal static extern int libvlc_media_player_get_chapter_count(IntPtr p);
    [DllImport(Lib, CallingConvention = C)] internal static extern int libvlc_media_player_get_chapter(IntPtr p);
    [DllImport(Lib, CallingConvention = C)] internal static extern void libvlc_media_player_set_chapter(IntPtr p, int chapter);

    public static List<string> EqualizerPresets() => Enumerable.Range(0, (int)libvlc_audio_equalizer_get_preset_count())
        .Select(i => Marshal.PtrToStringUTF8(libvlc_audio_equalizer_get_preset_name((uint)i)) ?? "").ToList();

    /// <summary>The loudness of the ten bands (in dB) of one of VLC's ready-made settings.</summary>
    public static (float Preamp, float[] Bands) Preset(int index)
    {
        var eq = libvlc_audio_equalizer_new_from_preset((uint)index);
        var result = (libvlc_audio_equalizer_get_preamp(eq), Enumerable.Range(0, 10).Select(b => libvlc_audio_equalizer_get_amp_at_index(eq, (uint)b)).ToArray());
        libvlc_audio_equalizer_release(eq);
        return result;
    }
}

public enum TrackKind { Audio, Video, Subtitle }

/// <summary>How picture and sound are changed. The same settings are given to every screen.</summary>
public sealed class Effects
{
    public string? Aspect, Crop, Deinterlace;
    public float Zoom;                       // 0 = fit the window
    public int Channel = 1;                  // stereo
    public bool Adjust;
    public float Contrast = 1, Brightness = 1, Hue, Saturation = 1, Gamma = 1;
    public bool Equalizer;
    public float Preamp = 12;
    public float[] Bands = new float[10];
    public int AudioDelayMs, SubtitleDelayMs;
}

public sealed partial class Player
{
    public List<(int Id, string Name)> Tracks(TrackKind kind)
    {
        var list = kind switch { TrackKind.Audio => Vlc.libvlc_audio_get_track_description(_p), TrackKind.Video => Vlc.libvlc_video_get_track_description(_p), _ => Vlc.libvlc_video_get_spu_description(_p) };
        var tracks = new List<(int, string)>();
        for (var at = list; at != IntPtr.Zero;)
        {
            var t = Marshal.PtrToStructure<Vlc.TrackDescription>(at);
            tracks.Add((t.Id, Marshal.PtrToStringUTF8(t.Name) ?? "Track " + t.Id));
            at = t.Next;
        }
        if (list != IntPtr.Zero) Vlc.libvlc_track_description_list_release(list);
        return tracks;
    }

    public int Track(TrackKind kind) => kind switch { TrackKind.Audio => Vlc.libvlc_audio_get_track(_p), TrackKind.Video => Vlc.libvlc_video_get_track(_p), _ => Vlc.libvlc_video_get_spu(_p) };
    public void SetTrack(TrackKind kind, int id) => _ = kind switch { TrackKind.Audio => Vlc.libvlc_audio_set_track(_p, id), TrackKind.Video => Vlc.libvlc_video_set_track(_p, id), _ => Vlc.libvlc_video_set_spu(_p, id) };

    public List<(string Id, string Name)> OutputDevices()
    {
        var list = Vlc.libvlc_audio_output_device_enum(_p);
        var devices = new List<(string, string)>();
        for (var at = list; at != IntPtr.Zero;)
        {
            var d = Marshal.PtrToStructure<Vlc.OutputDevice>(at);
            devices.Add((Marshal.PtrToStringUTF8(d.Device) ?? "", Marshal.PtrToStringUTF8(d.Description) ?? ""));
            at = d.Next;
        }
        if (list != IntPtr.Zero) Vlc.libvlc_audio_output_device_list_release(list);
        return devices;
    }

    public void SetOutputDevice(string id) => Vlc.libvlc_audio_output_device_set(_p, IntPtr.Zero, id);

    public int Chapters => Math.Max(0, Vlc.libvlc_media_player_get_chapter_count(_p));
    public int Chapter { get => Vlc.libvlc_media_player_get_chapter(_p); set => Vlc.libvlc_media_player_set_chapter(_p, value); }

    public void Use(Effects e)
    {
        Vlc.libvlc_video_set_aspect_ratio(_p, e.Aspect);
        Vlc.libvlc_video_set_crop_geometry(_p, e.Crop);
        Vlc.libvlc_video_set_scale(_p, e.Zoom);
        Vlc.libvlc_video_set_deinterlace(_p, e.Deinterlace);
        Vlc.libvlc_audio_set_channel(_p, e.Channel);
        Vlc.libvlc_video_set_adjust_int(_p, 0, e.Adjust ? 1 : 0);
        if (e.Adjust)
        {
            var values = new[] { e.Contrast, e.Brightness, e.Hue, e.Saturation, e.Gamma };
            for (uint i = 0; i < values.Length; i++) Vlc.libvlc_video_set_adjust_float(_p, i + 1, values[i]);
        }
        if (e.Equalizer)
        {
            var eq = Vlc.libvlc_audio_equalizer_new();
            Vlc.libvlc_audio_equalizer_set_preamp(eq, e.Preamp);
            for (uint b = 0; b < 10; b++) Vlc.libvlc_audio_equalizer_set_amp_at_index(eq, e.Bands[b], b);
            Vlc.libvlc_media_player_set_equalizer(_p, eq);
            Vlc.libvlc_audio_equalizer_release(eq);
        }
        else Vlc.libvlc_media_player_set_equalizer(_p, IntPtr.Zero);
        Vlc.libvlc_audio_set_delay(_p, e.AudioDelayMs * 1000L);
        Vlc.libvlc_video_set_spu_delay(_p, e.SubtitleDelayMs * 1000L);
    }
}
