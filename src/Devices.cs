using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace PrimeVideoPlayer;

public enum Brand { Dahua, Hikvision, Other }

/// <summary>A DVR or NVR on the network. The password is kept encrypted for this Windows user only.</summary>
public class Device
{
    public string Name { get; set; } = "";
    public Brand Brand { get; set; }
    public string Host { get; set; } = "";
    public int Port { get; set; } = 554;
    public string User { get; set; } = "admin";
    public string Secret { get; set; } = "";
    public int Channels { get; set; } = 4;
    /// <summary>For "Other": the address after host:port, with {channel} and {sub} in it.</summary>
    public string Path { get; set; } = "/cam/realmonitor?channel={channel}&subtype={sub}";

    public void SetPassword(string plain) => Secret = plain.Length == 0 ? "" : Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(plain), null, DataProtectionScope.CurrentUser));
    public string Password()
    {
        try { return Secret.Length == 0 ? "" : Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(Secret), null, DataProtectionScope.CurrentUser)); }
        catch (Exception ex) when (ex is CryptographicException or FormatException) { return ""; }
    }

    private string Root() => "rtsp://" + (User.Length == 0 ? "" : Uri.EscapeDataString(User) + ":" + Uri.EscapeDataString(Password()) + "@") + Host + ":" + Port;

    /// <summary>Live picture. The sub stream is smaller: right for a wall of many cameras.</summary>
    public string Live(int channel, bool sub) => Brand switch
    {
        Brand.Dahua => $"{Root()}/cam/realmonitor?channel={channel}&subtype={(sub ? 1 : 0)}",
        Brand.Hikvision => $"{Root()}/Streaming/Channels/{channel}0{(sub ? 2 : 1)}",
        _ => Root() + Path.Replace("{channel}", channel.ToString()).Replace("{sub}", sub ? "1" : "0"),
    };

    /// <summary>The recording stored on the DVR, between two times of the DVR's own clock. Null if the brand has no known form.</summary>
    public string? Recorded(int channel, DateTime from, DateTime to)
    {
        string T(DateTime d, string format) => d.ToString(format, CultureInfo.InvariantCulture);
        return Brand switch
        {
            Brand.Dahua => $"{Root()}/cam/playback?channel={channel}&starttime={T(from, "yyyy_MM_dd_HH_mm_ss")}&endtime={T(to, "yyyy_MM_dd_HH_mm_ss")}",
            Brand.Hikvision => $"{Root()}/Streaming/tracks/{channel}01?starttime={T(from, "yyyyMMdd'T'HHmmss'Z'")}&endtime={T(to, "yyyyMMdd'T'HHmmss'Z'")}",
            _ => null,
        };
    }

    public static string File { get; set; } = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PrimeVideoPlayer", "devices.json");

    public static List<Device> Load()
    {
        try { return System.IO.File.Exists(File) ? JsonSerializer.Deserialize<List<Device>>(System.IO.File.ReadAllText(File)) ?? new() : new(); }
        catch (Exception ex) when (ex is JsonException or IOException) { return new(); }
    }

    public static void Save(IEnumerable<Device> devices)
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(File)!);
        System.IO.File.WriteAllText(File, JsonSerializer.Serialize(devices, new JsonSerializerOptions { WriteIndented = true }));
    }
}
