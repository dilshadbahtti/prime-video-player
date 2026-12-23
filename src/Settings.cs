using System.IO;
using System.Text;
using System.Text.Json;

namespace PrimeVideoPlayer;

/// <summary>What the player remembers between starts. Kept in the user's AppData.</summary>
public sealed class Settings
{
    public List<string> Recent { get; set; } = new();
    public Dictionary<string, long> Positions { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public bool Resume { get; set; } = true;
    public bool HardwareDecoding { get; set; } = true;
    public bool OnTop { get; set; }
    public int Volume { get; set; } = 80;
    public int Repeat { get; set; }          // 0 = off, 1 = whole list, 2 = this file
    public bool Shuffle { get; set; }

    public static string File { get; set; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PrimeVideoPlayer", "settings.json");

    public static Settings Load()
    {
        try
        {
            if (!System.IO.File.Exists(File)) return new();
            var s = JsonSerializer.Deserialize<Settings>(System.IO.File.ReadAllText(File)) ?? new();
            s.Positions = new(s.Positions, StringComparer.OrdinalIgnoreCase);
            return s;
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException) { return new(); }
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(File)!);
            System.IO.File.WriteAllText(File, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    public void Opened(string source)
    {
        Recent.RemoveAll(r => r.Equals(source, StringComparison.OrdinalIgnoreCase));
        Recent.Insert(0, source);
        if (Recent.Count > 12) Recent.RemoveRange(12, Recent.Count - 12);
    }

    /// <summary>Where to go on next time: only for the middle of something longer than two minutes.</summary>
    public void Left(string file, long time, long length)
    {
        Positions.Remove(file);
        if (length > 120_000 && time > 15_000 && time < length - 15_000) Positions[file] = time;
        while (Positions.Count > 200) Positions.Remove(Positions.Keys.First());
    }

    // ------------------------------------------------------------ playlists (.m3u)
    public static void SaveList(string playlist, IEnumerable<string> files) =>
        System.IO.File.WriteAllLines(playlist, new[] { "#EXTM3U" }.Concat(files), Encoding.UTF8);

    public static List<string> ReadList(string playlist)
    {
        var folder = Path.GetDirectoryName(Path.GetFullPath(playlist))!;
        return System.IO.File.ReadAllLines(playlist).Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith('#'))
            .Select(l => l.Contains("://") ? l : Path.GetFullPath(l, folder))
            .Where(l => l.Contains("://") || System.IO.File.Exists(l)).ToList();
    }
}
