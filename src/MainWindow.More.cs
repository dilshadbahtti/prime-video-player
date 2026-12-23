using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;

namespace PrimeVideoPlayer;

/// <summary>The player's own menus: recent files, streams, tracks, picture, effects, lists.</summary>
public partial class MainWindow
{
    private readonly Settings _settings = Settings.Load();
    private readonly Effects _effects = new();
    private readonly Dictionary<string, List<long>> _marks = new(StringComparer.OrdinalIgnoreCase);
    private bool _quitAtEnd, _minimal;
    private EffectsWindow? _effectsWindow;

    private void SetUpMore()
    {
        Volume.Value = Math.Clamp(_settings.Volume, 0, 100);
        Topmost = OnTopItem.IsChecked = _settings.OnTop;
        ShowModes();

        Fill(RecentMenu, () => _settings.Recent.Select(r => Item(r.Contains("://") ? Hidden(r) : Path.GetFileName(r), false, async () => await OpenSourceAsync(r), r.Contains("://") ? Hidden(r) : r))
            .Cast<object>().Concat(_settings.Recent.Count == 0 ? new object[] { Nothing() } : new object[] { new Separator(), Item("Clear", false, () => { _settings.Recent.Clear(); _settings.Positions.Clear(); }) }));

        Fill(AudioTrackMenu, () => TrackItems(TrackKind.Audio));
        Fill(VideoTrackMenu, () => TrackItems(TrackKind.Video));
        Fill(SubTrackMenu, () => TrackItems(TrackKind.Subtitle));
        Fill(DeviceMenu, () => _selected.Player is { } p && _selected.Source.Length > 0
            ? p.OutputDevices().Select(d => (object)Item(d.Name, false, () => p.SetOutputDevice(d.Id))) : new object[] { Nothing() });
        Fill(StereoMenu, () => new[] { ("Stereo", 1), ("Reverse stereo", 2), ("Left only", 3), ("Right only", 4) }
            .Select(c => (object)Item(c.Item1, _effects.Channel == c.Item2, () => { _effects.Channel = c.Item2; ApplyAll(); })));
        Fill(ZoomMenu, () => new[] { ("Fit window", 0f), ("Quarter", 0.25f), ("Half", 0.5f), ("Original", 1f), ("Double", 2f) }
            .Select(z => (object)Item(z.Item1, _effects.Zoom == z.Item2, () => { _effects.Zoom = z.Item2; ApplyAll(); })));
        Choices(AspectMenu, new[] { "16:9", "4:3", "1:1", "16:10", "2.21:1", "2.35:1", "5:4" }, () => _effects.Aspect, v => _effects.Aspect = v);
        Choices(CropMenu, new[] { "16:9", "4:3", "1:1", "16:10", "1.85:1", "2.39:1", "5:4" }, () => _effects.Crop, v => _effects.Crop = v);
        Choices(DeinterlaceMenu, new[] { "blend", "bob", "linear", "yadif", "yadif2x" }, () => _effects.Deinterlace, v => _effects.Deinterlace = v);
        Fill(BookmarkMenu, Bookmarks);
        Fill(ChapterMenu, () => _selected.Player is { Chapters: > 1 } p
            ? Enumerable.Range(0, p.Chapters).Select(i => (object)Item("Chapter " + (i + 1), p.Chapter == i, () => p.Chapter = i)) : new object[] { Nothing() });
    }

    private static MenuItem Item(string header, bool ticked, Action run, string? tip = null)
    {
        // an underscore in a file name is not a shortcut letter
        var item = new MenuItem { Header = header.Replace("_", "__"), IsChecked = ticked, ToolTip = tip };
        item.Click += (_, _) => run();
        return item;
    }

    private static MenuItem Nothing() => new() { Header = "(nothing)", IsEnabled = false };

    private static void Fill(MenuItem menu, Func<IEnumerable<object>> items)
    {
        menu.Items.Add(Nothing());   // makes it a sub-menu
        menu.SubmenuOpened += (_, e) => { if (e.OriginalSource != menu) return; menu.Items.Clear(); foreach (var i in items()) menu.Items.Add(i); };
    }

    private void Choices(MenuItem menu, string[] values, Func<string?> now, Action<string?> set) => Fill(menu, () =>
        new string?[] { null }.Concat(values).Select(v => (object)Item(v ?? "Default", now() == v, () => { set(v); ApplyAll(); })));

    private IEnumerable<object> TrackItems(TrackKind kind)
    {
        if (_selected.Player is not { } p || _selected.Source.Length == 0) return new object[] { Nothing() };
        var now = p.Track(kind);
        var items = p.Tracks(kind).Select(t => (object)Item(t.Name, t.Id == now, () => p.SetTrack(kind, t.Id))).ToList();
        return items.Count > 0 ? items : new List<object> { Nothing() };
    }

    // ------------------------------------------------------------ opening
    private async Task OpenSourceAsync(string source)
    {
        if (source.Contains("://")) PlayStream(source);
        else if (File.Exists(source)) await OpenAsync(new List<string> { source });
        else Say("The file is not there any more:\n" + source);
    }

    // passwords inside an address are not shown
    private static string Hidden(string url) => System.Text.RegularExpressions.Regex.Replace(url, "://[^/@]+@", "://");

    private void PlayStream(string url)
    {
        var tile = _selected;
        _originals.Remove(tile); StopRecording(tile);
        tile.Play(url, Hidden(url), live: true, ":network-caching=1200");
        Apply(tile);
        Title = Hidden(url) + " - Prime Video Player";
        if (!url.Contains('@')) _settings.Opened(url);   // an address with a password is not remembered
    }

    private void OpenStream_Click(object sender, RoutedEventArgs e) => AskStream("");
    private void Paste_Click(object sender, RoutedEventArgs e) => AskStream(Clipboard.ContainsText() ? Clipboard.GetText().Trim() : "");

    private void AskStream(string start)
    {
        if (Dialogs.Prompt(this, "Open network stream", "Address (http, https, rtsp, rtmp, udp ...)", start) is not { } url) return;
        if (!Uri.TryCreate(url, UriKind.Absolute, out var u) || u.IsFile) { Say("Give a full address, for example rtsp://192.168.1.108:554/..."); return; }
        PlayStream(url);
    }

    private async void OpenList_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = "Playlists|*.m3u;*.m3u8" };
        if (dlg.ShowDialog(this) != true) return;
        var files = Settings.ReadList(dlg.FileName).Where(f => !f.Contains("://")).ToList();
        if (files.Count == 0) { Say("No files of this list were found."); return; }
        await OpenAsync(files);
        Side.Visibility = Visibility.Visible;
    }

    private void SaveList_Click(object sender, RoutedEventArgs e)
    {
        var files = Playlist.Items.OfType<FileItem>().Select(i => i.Path).ToList();
        if (files.Count == 0) { Say("The list is empty."); return; }
        var dlg = new SaveFileDialog { Filter = "Playlist|*.m3u8", FileName = "My playlist" };
        if (dlg.ShowDialog(this) == true) Settings.SaveList(dlg.FileName, files);
    }

    private void QuitAtEnd_Click(object sender, RoutedEventArgs e) => _quitAtEnd = ((MenuItem)sender).IsChecked;

    // ------------------------------------------------------------ moving inside a video
    private void Jump(long ms) { foreach (var t in Targets().Where(t => !t.Live)) t.Player!.Time = Math.Max(0, t.Player.Time + ms); }
    private void JumpForward_Click(object sender, RoutedEventArgs e) => Jump(10_000);
    private void JumpBack_Click(object sender, RoutedEventArgs e) => Jump(-10_000);

    private void JumpTo_Click(object sender, RoutedEventArgs e)
    {
        if (_selected.Source.Length == 0 || _selected.Live) return;
        if (Dialogs.Prompt(this, "Jump to time", "Time (mm:ss or h:mm:ss)", Time(_selected.Player!.Time)) is not { } text) return;
        var parts = text.Split(':');
        long seconds = 0;
        foreach (var part in parts)
            if (parts.Length > 3 || !int.TryParse(part, out var n) || n < 0) { Say("Write the time like 01:30 or 1:05:00."); return; }
            else seconds = seconds * 60 + n;
        _selected.Player.Time = seconds * 1000;
    }

    private IEnumerable<object> Bookmarks()
    {
        if (_selected.Source.Length == 0 || _selected.Live) return new object[] { Nothing() };
        var tile = _selected;
        var marks = _marks.TryGetValue(tile.Source, out var m) ? m : _marks[tile.Source] = new();
        var items = new List<object> { Item("Add bookmark here", false, () => { marks.Add(tile.Player!.Time); marks.Sort(); }) };
        if (marks.Count > 0) { items.Add(new Separator()); items.AddRange(marks.Select(at => Item(Time(at), false, () => tile.Player!.Time = at))); items.Add(Item("Clear bookmarks", false, marks.Clear)); }
        return items;
    }

    // ------------------------------------------------------------ repeat, shuffle, what follows
    private void Repeat_Click(object sender, RoutedEventArgs e) { _settings.Repeat = (_settings.Repeat + 1) % 3; ShowModes(); }
    private void Shuffle_Click(object sender, RoutedEventArgs e) { _settings.Shuffle = !_settings.Shuffle; ShowModes(); }

    private void ShowModes()
    {
        var on = (Brush)FindResource("Accent");
        var off = (Brush)FindResource("Text");
        RepeatIcon.Fill = _settings.Repeat > 0 ? on : off;
        RepeatOne.Visibility = _settings.Repeat == 2 ? Visibility.Visible : Visibility.Collapsed;
        ShuffleIcon.Fill = _settings.Shuffle ? on : off;
        RepeatItem.Header = "Repeat: " + new[] { "off", "whole list", "this file" }[_settings.Repeat];
        ShuffleItem.IsChecked = _settings.Shuffle;
    }

    private async Task FinishedAsync()
    {
        var tile = _selected;
        if (_settings.Repeat == 2) { tile.Play(tile.Source, tile.Label, live: false); Apply(tile); _ended = ""; return; }
        var count = Playlist.Items.Count;
        var next = Playlist.SelectedIndex + 1;
        if (_settings.Shuffle && count > 1) do next = Random.Shared.Next(count); while (next == Playlist.SelectedIndex);
        else if (next >= count && _settings.Repeat == 1 && count > 0) next = 0;
        if (next >= 0 && next < count && Playlist.Items[next] is FileItem item)
        {
            Playlist.SelectedIndex = next;
            _ended = "";
            if (count == 1) { tile.Play(tile.Source, tile.Label, live: false); Apply(tile); }
            else await PlayFileAsync(tile, item.Path);
        }
        else if (_quitAtEnd) Close();
    }

    // ------------------------------------------------------------ remembering the place
    private void Remember(VideoTile tile)
    {
        if (tile.Player is { } p && !tile.Live && _originals.TryGetValue(tile, out var file) && p.State is PlayState.Playing or PlayState.Paused)
            _settings.Left(file, p.Time, p.Length);
    }

    // ------------------------------------------------------------ tools and view
    private void Effects_Click(object sender, RoutedEventArgs e)
    {
        if (_effectsWindow != null) { _effectsWindow.Activate(); return; }
        _effectsWindow = new EffectsWindow(this, _effects, ApplyAll);
        _effectsWindow.Closed += (_, _) => _effectsWindow = null;
        _effectsWindow.Show();
    }

    private async void MediaInfo_Click(object sender, RoutedEventArgs e)
    {
        if (!_originals.TryGetValue(_selected, out var file)) { Say("Play a file first."); return; }
        var info = new ProcessStartInfo(Recordings.Ffmpeg) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true };
        foreach (var a in new[] { "-hide_banner", "-i", file }) info.ArgumentList.Add(a);
        using var p = Process.Start(info)!;
        var text = await p.StandardError.ReadToEndAsync();
        await p.WaitForExitAsync();
        var lines = text.Split('\n').Select(l => l.TrimEnd()).Where(l => l.Length > 0 && !l.StartsWith("At least one output"));
        Dialogs.Text(this, "Media information", $"File: {file}\nSize: {new FileInfo(file).Length / 1048576.0:N1} MB\n\n" + string.Join("\n", lines));
    }

    private void Preferences_Click(object sender, RoutedEventArgs e)
    {
        if (Dialogs.Preferences(this, _settings)) _settings.Save();
    }

    private void OnTop_Click(object sender, RoutedEventArgs e) => Topmost = _settings.OnTop = OnTopItem.IsChecked;

    private void Minimal_Click(object sender, RoutedEventArgs e)
    {
        _minimal = !_minimal;
        TopBar.Visibility = BottomBar.Visibility = _minimal ? Visibility.Collapsed : Visibility.Visible;
    }

    private void Playlist_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Delete || Playlist.SelectedItem is not FileItem item) return;
        // only the list changes; the file itself is not touched
        Playlist.ItemsSource = Playlist.Items.OfType<FileItem>().Where(i => i != item).ToList();
        e.Handled = true;
    }
}
