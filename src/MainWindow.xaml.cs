using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.Win32;

namespace PrimeVideoPlayer;

public partial class MainWindow : Window
{
    private sealed record FileItem(string Name, string Path);
    private sealed record Camera(Device Device, int Channel);

    private readonly List<VideoTile> _tiles = new();
    private VideoTile _selected = null!;
    private List<Device> _devices = Device.Load();
    private readonly string _temp = Path.Combine(Path.GetTempPath(), "PrimeVideoPlayer", Guid.NewGuid().ToString("N")[..8]);
    private readonly Dictionary<string, string> _prepared = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<VideoTile, string> _originals = new();   // the file the person opened, per screen
    private readonly Dictionary<VideoTile, LiveRecorder> _recording = new();
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(400) };
    private readonly Dictionary<VideoTile, DateTime> _lost = new();
    private readonly Dictionary<VideoTile, object> _asked = new();
    private readonly CancellationTokenSource _closing = new();
    private bool _dragging, _full;
    private string _ended = "";
    private bool _stopping, _stopped;

    public MainWindow()
    {
        InitializeComponent();
        foreach (var rate in new[] { 0.25f, 0.5f, 1f, 1.5f, 2f, 4f, 8f, 16f })
        {
            var item = new MenuItem { Header = rate.ToString(System.Globalization.CultureInfo.InvariantCulture) + "x", Tag = rate, IsChecked = rate == 1f };
            item.Click += Speed_Click;
            SpeedMenu.Items.Add(item);
        }
        ShowMute();
        Vlc.HardwareDecoding = _settings.HardwareDecoding;
        SetUpMore();
        SourceInitialized += (_, _) => DarkTitle();
        SetLayout(1);
        ListDevices();
        Seek.AddHandler(Thumb.DragStartedEvent, new DragStartedEventHandler((_, _) => _dragging = true));
        Seek.AddHandler(Thumb.DragCompletedEvent, new DragCompletedEventHandler((_, _) => { _dragging = false; SeekTo(Seek.Value); }));
        Seek.PreviewMouseLeftButtonUp += (_, _) => { if (!_dragging) Dispatcher.BeginInvoke(() => SeekTo(Seek.Value)); };
        PreviewKeyDown += Keys_Down;
        _timer.Tick += (_, _) => Tick();
        Loaded += async (_, _) =>
        {
            _timer.Start();
            var files = Environment.GetCommandLineArgs().Skip(1).Where(File.Exists).Select(Path.GetFullPath).ToList();
            if (files.Count > 0) await OpenAsync(files);
        };
        Closing += async (_, e) =>
        {
            if (_stopped) return;
            e.Cancel = true;
            if (_stopping) return;
            _stopping = true;
            // the pictures are stopped while their windows still exist, and off the window's own thread, or VLC can hang
            _closing.Cancel(); _timer.Stop(); Hide();
            foreach (var t in _tiles) { Remember(t); StopRecording(t); }
            _settings.Volume = (int)Volume.Value; _settings.Save();
            var stop = Task.Run(() => { foreach (var t in _tiles) t.Close(); });
            var done = await Task.WhenAny(stop, Task.Delay(5000)) == stop;
            try { if (Directory.Exists(_temp)) Directory.Delete(_temp, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            if (!done) Environment.Exit(0);
            _stopped = true;
            Close();
        };
    }

    private void Say(string text) => MessageBox.Show(this, text, "Prime Video Player");

    // ------------------------------------------------------------ the wall
    private void SetLayout(int side)
    {
        while (_tiles.Count < side * side)
        {
            var tile = new VideoTile();
            tile.Chosen += Choose;
            tile.Enlarge += t => { if (Wall.Columns == 1 && _side > 1) ShowTiles(); else Enlarge(t); };
            tile.FullScreen += () => Dispatcher.BeginInvoke(() => Full_Click(this, new RoutedEventArgs()));
            tile.Dropped += files => Dispatcher.BeginInvoke(async () => await DropAsync(files));
            tile.Plain = !DvrMode.IsChecked;
            tile.MenuAsked += () => Dispatcher.BeginInvoke(ShowMenu);
            _tiles.Add(tile);
        }
        for (var i = side * side; i < _tiles.Count; i++) { StopRecording(_tiles[i]); _tiles[i].Clear(); _originals.Remove(_tiles[i]); }
        _side = side;
        ShowTiles();
        if (_selected == null || _tiles.IndexOf(_selected) >= side * side) Choose(_tiles[0]);
    }

    private int _side = 1;

    private void ShowTiles()
    {
        foreach (var t in _tiles) if (!Wall.Children.Contains(t)) Wall.Children.Add(t);
        Wall.Rows = Wall.Columns = _side;
        for (var i = 0; i < _tiles.Count; i++) _tiles[i].Visibility = i < _side * _side ? Visibility.Visible : Visibility.Collapsed;
    }

    // the others are only hidden, so their pictures keep running
    private void Enlarge(VideoTile tile)
    {
        foreach (var t in _tiles) t.Visibility = t == tile ? Visibility.Visible : Visibility.Collapsed;
        Wall.Rows = Wall.Columns = 1;
    }

    private void Choose(VideoTile tile)
    {
        foreach (var t in _tiles) t.Select(t == tile);
        _selected = tile;
    }

    private void Layout_Click(object sender, RoutedEventArgs e) => SetLayout(int.Parse((string)((FrameworkElement)sender).Tag));

    private VideoTile NextFree() => _tiles.Take(_side * _side).FirstOrDefault(t => t.Source.Length == 0) ?? _selected;

    // ------------------------------------------------------------ simple player and DVR
    private Visibility _sideBefore = Visibility.Collapsed;

    private void Dvr_Click(object sender, RoutedEventArgs e)
    {
        var dvr = DvrMode.IsChecked;
        DvrTab.Visibility = AllTiles.Visibility = Side.Visibility = dvr ? Visibility.Visible : Visibility.Collapsed;
        foreach (var t in _tiles) t.Plain = !dvr;
        if (dvr) { Side.SelectedIndex = 1; return; }
        AllTiles.IsChecked = false; Side.SelectedIndex = 0;
        SetLayout(1);
    }

    private void List_Click(object sender, RoutedEventArgs e)
    {
        Side.Visibility = Side.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
        if (!DvrMode.IsChecked) Side.SelectedIndex = 0;
    }

    private void Subtitles_Click(object sender, RoutedEventArgs e)
    {
        var tile = _selected;
        if (tile.Source.Length == 0 || tile.Live) { Say("Play a video first."); return; }
        var dlg = new OpenFileDialog { Filter = "Subtitles|*.srt;*.ass;*.ssa;*.sub;*.vtt|All files|*.*" };
        if (dlg.ShowDialog(this) != true) return;
        var at = tile.Player!.Time / 1000;
        tile.Play(tile.Source, tile.Label, live: false, ":sub-file=" + dlg.FileName, ":start-time=" + Math.Max(0, at));
        Apply(tile);
    }

    // ------------------------------------------------------------ files
    private async void OpenFiles_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Multiselect = true, Filter = "Video, audio and DVR files|" + string.Join(";", Recordings.Kinds.Concat(Recordings.AudioKinds).Select(k => "*" + k)) + "|All files|*.*" };
        if (dlg.ShowDialog(this) == true) await OpenAsync(dlg.FileNames.ToList());
    }

    private async void OpenFolder_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFolderDialog { Title = "Folder with recordings (folders inside are searched too)" };
        if (dlg.ShowDialog(this) != true) return;
        var found = Directory.EnumerateFiles(dlg.FolderName, "*", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true })
            .Where(Recordings.IsMedia).Order(StringComparer.CurrentCultureIgnoreCase).ToList();
        if (found.Count == 0) { Say("No video files in this folder."); return; }
        await OpenAsync(found);
    }

    private async Task OpenAsync(List<string> files)
    {
        var items = files.Select(f => new FileItem(Path.GetFileName(f), f)).ToList();
        var screens = _side * _side;
        var chosen = 0;
        if (files.Count == 1 && screens == 1 && Path.GetDirectoryName(files[0]) is { } folder)
        {
            var near = Directory.EnumerateFiles(folder, "*", new EnumerationOptions { IgnoreInaccessible = true }).Where(Recordings.IsAudio(files[0]) ? Recordings.IsAudio : Recordings.IsVideo)
                .Order(StringComparer.CurrentCultureIgnoreCase).ToList();
            var at = near.FindIndex(f => f.Equals(files[0], StringComparison.OrdinalIgnoreCase));
            if (at >= 0) { chosen = at; items = near.Select(f => new FileItem(Path.GetFileName(f), f)).ToList(); }
        }
        Playlist.ItemsSource = items; Side.SelectedIndex = 0;
        if (screens == 1) { Playlist.SelectedIndex = chosen; await PlayFileAsync(_selected, items[chosen].Path); return; }
        for (var i = 0; i < Math.Min(screens, files.Count); i++) await PlayFileAsync(_tiles[i], files[i]);
        AllTiles.IsChecked = true;
    }

    private async Task PlayFileAsync(VideoTile tile, string file)
    {
        var source = file;
        var ask = _asked[tile] = new object();
        Remember(tile);
        if (Recordings.IsDvr(file) && !_prepared.TryGetValue(file, out source!))
        {
            Status.Text = "Preparing " + Path.GetFileName(file) + " ...";
            Directory.CreateDirectory(_temp);
            source = Path.Combine(_temp, Guid.NewGuid().ToString("N")[..8] + "-" + Path.GetFileNameWithoutExtension(file) + ".mkv");
            try
            {
                var (ok, error) = await Recordings.ConvertAsync(file, source, stop: _closing.Token);
                if (!ok) { Status.Text = "Failed."; Say($"This recording could not be read:\n{Path.GetFileName(file)}\n\n{error}\n\nIf the DVR encrypted it, export it again from the DVR without a password."); return; }
            }
            catch (OperationCanceledException) { return; }
            _prepared[file] = source;
        }
        if (_asked[tile] != ask) return;   // something else was asked for while this was being prepared
        _originals[tile] = file; StopRecording(tile);
        var resume = _settings.Resume && _settings.Positions.TryGetValue(file, out var left) ? new[] { ":start-time=" + left / 1000 } : Array.Empty<string>();
        tile.Play(source, Path.GetFileName(file), live: false, resume);
        _settings.Opened(file);
        Title = Path.GetFileName(file) + " - Prime Video Player";
        Apply(tile);
        Status.Text = Path.GetFileName(file);
    }

    private async void Playlist_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (Playlist.SelectedItem is FileItem item) await PlayFileAsync(_selected, item.Path);
    }

    private async Task Step(int by)
    {
        if (Playlist.Items.Count == 0) return;
        Playlist.SelectedIndex = Math.Clamp(Playlist.SelectedIndex + by, 0, Playlist.Items.Count - 1);
        if (Playlist.SelectedItem is FileItem item) await PlayFileAsync(_selected, item.Path);
    }

    private async void Previous_Click(object sender, RoutedEventArgs e) => await Step(-1);
    private async void Next_Click(object sender, RoutedEventArgs e) => await Step(1);

    private async void Window_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is string[] paths) await DropAsync(paths);
    }

    private async Task DropAsync(string[] paths)
    {
        var files = paths.Where(File.Exists).ToList();
        if (files.Count > 0) await OpenAsync(files);
    }

    // ------------------------------------------------------------ controls
    private IEnumerable<VideoTile> Targets() => AllTiles.IsChecked == true ? _tiles.Where(t => t.Source.Length > 0) : new[] { _selected }.Where(t => t.Source.Length > 0);

    private float _rate = 1f;
    private bool _muted;

    private void Apply(VideoTile t)
    {
        if (t.Player == null) return;
        t.Player.Volume = (int)Volume.Value; t.Player.Mute = _muted;
        t.Player.Use(_effects);
        if (!t.Live) t.Player.Rate = _rate;
    }

    private void PlayPause_Click(object sender, RoutedEventArgs e)
    {
        var targets = Targets().ToList();
        if (targets.Count == 0) return;
        var pause = targets.Any(t => t.Player!.State == PlayState.Playing);
        foreach (var t in targets)
            if (pause) t.Player!.Pause(true);
            else if (t.Player!.State is PlayState.Ended or PlayState.Stopped or PlayState.Error) t.Play(t.Source, t.Label, t.Live);
            else t.Player.Resume();
    }

    private void Stop_Click(object sender, RoutedEventArgs e)
    {
        foreach (var t in Targets().ToList()) { Remember(t); StopRecording(t); t.Clear(); _originals.Remove(t); }
    }

    private void Frame_Click(object sender, RoutedEventArgs e) { foreach (var t in Targets()) t.Player!.NextFrame(); }
    private void ApplyAll() { foreach (var t in _tiles) if (t.Source.Length > 0) Apply(t); }
    private void Volume_Changed(object sender, RoutedEventArgs e) => ApplyAll();

    private void Speed_Click(object sender, RoutedEventArgs e)
    {
        _rate = (float)((MenuItem)sender).Tag;
        foreach (MenuItem item in SpeedMenu.Items) item.IsChecked = (float)item.Tag == _rate;
        SpeedText.Text = _rate == 1f ? "" : ((MenuItem)sender).Header.ToString();
        ApplyAll();
    }

    private void ShowMute() => MuteIcon.Data = System.Windows.Media.Geometry.Parse(_muted
        ? "M4,9 H8 L13,5 V19 L8,15 H4 Z M15,9.5 L16.5,8 L18.5,10 L20.5,8 L22,9.5 L20,11.5 L22,13.5 L20.5,15 L18.5,13 L16.5,15 L15,13.5 L17,11.5 Z"
        : "M4,9 H8 L13,5 V19 L8,15 H4 Z M15,8 C17.6,10 17.6,14 15,16 L16,17.3 C19.6,14.6 19.6,9.4 16,6.7 Z");

    private void Mute_Click(object sender, RoutedEventArgs e) { _muted = !_muted; ShowMute(); ApplyAll(); }
    private void Louder_Click(object sender, RoutedEventArgs e) => Volume.Value += 5;
    private void Quieter_Click(object sender, RoutedEventArgs e) => Volume.Value -= 5;
    private void Exit_Click(object sender, RoutedEventArgs e) => Close();
    private void Keys_Click(object sender, RoutedEventArgs e) => Say("Space: play / pause\nLeft, Right: 5 seconds back / forward\nUp, Down: volume\nM: mute\nF or F11: full screen (Esc to leave)\nL: file list\nS: snapshot\n. (dot): one frame forward\nCtrl+O: open files\nCtrl+N: network stream\nCtrl+T: jump to time\nCtrl+E: effects\nCtrl+I: media information\nCtrl+H: minimal interface\nCtrl+P: preferences");
    private void About_Click(object sender, RoutedEventArgs e) => Say("Prime Video Player 1.0.0\nby Dilshad\n\nVideo engine: VLC (videolan.org). Recording and conversion: FFmpeg (ffmpeg.org).");

    [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    private void DarkTitle()
    {
        var on = 1;
        _ = DwmSetWindowAttribute(new System.Windows.Interop.WindowInteropHelper(this).Handle, 20, ref on, sizeof(int));
    }

    // right click on the picture
    private void ShowMenu()
    {
        var menu = new ContextMenu { Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint };
        void Add(string text, RoutedEventHandler run) { var item = new MenuItem { Header = text }; item.Click += run; menu.Items.Add(item); }
        Add("Open files...", OpenFiles_Click);
        Add("Play / Pause", PlayPause_Click);
        Add("Stop", Stop_Click);
        menu.Items.Add(new Separator());
        Add("Full screen", Full_Click);
        Add("Take snapshot", Snapshot_Click);
        Add("Load subtitle file...", Subtitles_Click);
        Add("Effects and filters...", Effects_Click);
        Add("Media information...", MediaInfo_Click);
        Add("Playlist", List_Click);
        menu.IsOpen = true;
    }

    private void SeekTo(double value)
    {
        foreach (var t in Targets()) if (!t.Live && t.Player!.Length > 0) t.Player.Time = (long)(t.Player.Length * value / 1000);
    }

    private void Keys_Down(object sender, KeyEventArgs e)
    {
        if (e.OriginalSource is TextBox or PasswordBox) return;
        if (Keyboard.Modifiers == ModifierKeys.Control)
        {
            Action? run = e.Key switch
            {
                Key.O => () => OpenFiles_Click(sender, e), Key.F => () => OpenFolder_Click(sender, e), Key.N => () => OpenStream_Click(sender, e), Key.V => () => Paste_Click(sender, e),
                Key.Y => () => SaveList_Click(sender, e), Key.R => () => Export_Click(sender, e), Key.Q => Close, Key.T => () => JumpTo_Click(sender, e), Key.E => () => Effects_Click(sender, e),
                Key.I => () => MediaInfo_Click(sender, e), Key.P => () => Preferences_Click(sender, e), Key.L => () => List_Click(sender, e), Key.H => () => Minimal_Click(sender, e), _ => null,
            };
            if (run != null) { e.Handled = true; run(); }
            return;
        }
        if (e.Key == Key.F1) Keys_Click(sender, e);
        else if (e.Key == Key.Space) PlayPause_Click(sender, e);
        else if (e.Key is Key.F11 or Key.F) Full_Click(sender, e);
        else if (e.Key == Key.M) Mute_Click(sender, e);
        else if (e.Key == Key.L) List_Click(sender, e);
        else if (e.Key is Key.Up or Key.Down) Volume.Value += e.Key == Key.Up ? 5 : -5;
        else if (e.Key == Key.Escape && _full) Full_Click(sender, e);
        else if (e.Key == Key.Escape && _minimal) Minimal_Click(sender, e);
        else if (e.Key is Key.Left or Key.Right) foreach (var t in Targets().Where(t => !t.Live)) t.Player!.Time = Math.Max(0, t.Player.Time + (e.Key == Key.Left ? -5000 : 5000));
        else if (e.Key == Key.OemPeriod) Frame_Click(sender, e);
        else if (e.Key == Key.S) Snapshot_Click(sender, e);
        else return;
        e.Handled = true;
    }

    private void Full_Click(object sender, RoutedEventArgs e)
    {
        _full = !_full;
        if (_full) _sideBefore = Side.Visibility;
        TopBar.Visibility = BottomBar.Visibility = _full ? Visibility.Collapsed : Visibility.Visible;
        Side.Visibility = _full ? Visibility.Collapsed : _sideBefore;
        if (_full) { WindowState = WindowState.Normal; WindowStyle = WindowStyle.None; WindowState = WindowState.Maximized; }
        else { WindowStyle = WindowStyle.SingleBorderWindow; WindowState = WindowState.Normal; }
    }

    private static string Time(long ms) { var t = TimeSpan.FromMilliseconds(Math.Max(0, ms)); return t.TotalHours >= 1 ? t.ToString(@"h\:mm\:ss") : t.ToString(@"mm\:ss"); }

    private void Tick()
    {
        // the simple player goes on by itself: next file, repeat or shuffle
        if (!DvrMode.IsChecked && _selected.Source.Length > 0 && !_selected.Live && _selected.Player?.State == PlayState.Ended && _ended != _selected.Source)
        {
            _ended = _selected.Source;
            if (_originals.TryGetValue(_selected, out var done)) _settings.Positions.Remove(done);
            _ = FinishedAsync();
        }
        else if (_selected.Player?.State == PlayState.Playing) _ended = "";
        // a camera that dropped out is asked again after a few seconds
        foreach (var t in _tiles.Where(t => t.Live && t.Source.Length > 0 && t.Player != null))
        {
            if (t.Player!.State is not (PlayState.Ended or PlayState.Error))
            {
                if (_lost.Remove(t)) Status.Text = "";
                continue;
            }
            if (!_lost.TryGetValue(t, out var since)) { _lost[t] = DateTime.UtcNow; Status.Text = "Lost " + t.Label + ", trying again ..."; }
            else if ((DateTime.UtcNow - since).TotalSeconds > 5) {
                _lost.Remove(t);
                StartLive(t, t.Source, t.Label);
            }
        }
        // a recording that ended because the camera dropped goes on in a new file
        foreach (var (t, r) in _recording.Where(x => !x.Value.Running && x.Key.Player?.State == PlayState.Playing).ToList())
        {
            r.Dispose();
            _recording[t] = new LiveRecorder(t.Source, OutputName(t.Label, ".ts"));
        }
        RecordButton.Header = _recording.ContainsKey(_selected) ? "Stop recording" : "Record live camera";
        var playing = _selected.Player?.State == PlayState.Playing;
        PlayIcon.Data = System.Windows.Media.Geometry.Parse(playing ? "M7,5 H10.5 V19 H7 Z M13.5,5 H17 V19 H13.5 Z" : "M8,5 L19,12 L8,19 Z");
        if (_selected.Player is not { } p || _selected.Source.Length == 0) { TimeText.Text = "00:00 / 00:00"; if (!_dragging) Seek.Value = 0; return; }
        var length = p.Length; var now = p.Time; var (w, h) = p.Size;
        TimeText.Text = (_selected.Live ? "LIVE " + Time(now) : Time(now) + " / " + Time(length)) + (w > 0 ? $"   {w}x{h}" : "");
        if (!_dragging && !Seek.IsMouseCaptureWithin) Seek.Value = !_selected.Live && length > 0 ? 1000.0 * now / length : 0;
    }

    // ------------------------------------------------------------ pictures, recording, saving
    /// <summary>Videos, unless Windows protects it from new programs; then a folder of our own.</summary>
    private static string OutputFolder()
    {
        foreach (var root in new[] { Environment.SpecialFolder.MyVideos, Environment.SpecialFolder.UserProfile })
        {
            var folder = Path.Combine(Environment.GetFolderPath(root), "Prime Video Player");
            try
            {
                Directory.CreateDirectory(folder);
                var probe = Path.Combine(folder, Guid.NewGuid().ToString("N") + ".tmp");
                using (new FileStream(probe, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose)) { }
                return folder;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        return Directory.CreateDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PrimeVideoPlayer", "Saved")).FullName;
    }

    private static string OutputName(string label, string extension)
    {
        var outputs = OutputFolder();
        var safe = string.Concat(label.Split(Path.GetInvalidFileNameChars())).Trim();
        var name = Path.Combine(outputs, $"{(safe.Length == 0 ? "video" : safe)} {DateTime.Now:yyyy-MM-dd HH-mm-ss}");
        var file = name + extension;
        for (var i = 2; File.Exists(file); i++) file = $"{name} ({i}){extension}";
        return file;
    }

    private void Snapshot_Click(object sender, RoutedEventArgs e)
    {
        if (_selected.Source.Length == 0) return;
        var file = OutputName(_selected.Label, ".png");
        Status.Text = _selected.Player!.Snapshot(file) ? "Picture saved: " + file : "No picture yet.";
    }

    private void StartLive(VideoTile tile, string url, string label)
    {
        tile.Play(url, label, live: true, ":rtsp-tcp", ":network-caching=600");
        Apply(tile);
    }

    private void Record_Click(object sender, RoutedEventArgs e)
    {
        var tile = _selected;
        if (tile.Source.Length == 0 || !tile.Live) { Say("Choose a screen that shows a live camera, then press Record."); return; }
        if (_recording.ContainsKey(tile)) { StopRecording(tile); return; }
        _recording[tile] = new LiveRecorder(tile.Source, OutputName(tile.Label, ".ts"));
        Status.Text = "Recording to " + _recording[tile].File;
    }

    private void StopRecording(VideoTile tile)
    {
        if (!_recording.Remove(tile, out var r)) return;
        r.Dispose();
        Status.Text = File.Exists(r.File) && new FileInfo(r.File).Length > 0 ? "Saved: " + r.File : "Nothing was recorded.";
    }

    private async void Export_Click(object sender, RoutedEventArgs e)
    {
        if (!_originals.TryGetValue(_selected, out var source)) { Say("Play a recording first."); return; }
        if (Dialogs.Range(this, _selected.Player?.Length ?? 0) is not { } range) return;
        var dlg = new SaveFileDialog { Filter = "MP4 video|*.mp4|MKV video|*.mkv", FileName = Path.GetFileNameWithoutExtension(source), InitialDirectory = Path.GetDirectoryName(source) };
        if (dlg.ShowDialog(this) != true) return;
        if (string.Equals(dlg.FileName, source, StringComparison.OrdinalIgnoreCase)) { Say("Give the new file a different name."); return; }
        Status.Text = "Saving ...";
        try
        {
            var (ok, error) = await Recordings.ConvertAsync(source, dlg.FileName, range.From, range.To, _closing.Token);
            Status.Text = ok ? "Saved: " + dlg.FileName : "Failed.";
            if (!ok) Say(error);
        }
        catch (OperationCanceledException) { }
    }

    // ------------------------------------------------------------ DVRs
    private void ListDevices()
    {
        Devices.Items.Clear();
        foreach (var d in _devices)
        {
            var node = new TreeViewItem { Header = $"{d.Name}  ({d.Brand})", Tag = d, IsExpanded = true };
            for (var c = 1; c <= d.Channels; c++) node.Items.Add(new TreeViewItem { Header = "Camera " + c, Tag = new Camera(d, c) });
            Devices.Items.Add(node);
        }
    }

    private Device? ChosenDevice() => (Devices.SelectedItem as TreeViewItem)?.Tag switch { Device d => d, Camera c => c.Device, _ => _devices.Count == 1 ? _devices[0] : null };

    private void AddDevice_Click(object sender, RoutedEventArgs e)
    {
        var device = new Device { Name = "DVR " + (_devices.Count + 1) };
        if (!Dialogs.EditDevice(this, device)) return;
        _devices.Add(device); Device.Save(_devices); ListDevices(); Side.SelectedIndex = 1;
    }

    private void EditDevice_Click(object sender, RoutedEventArgs e)
    {
        if (ChosenDevice() is not { } d) { Say("Choose a DVR in the list first."); return; }
        if (Dialogs.EditDevice(this, d)) { Device.Save(_devices); ListDevices(); }
    }

    private void RemoveDevice_Click(object sender, RoutedEventArgs e)
    {
        if (ChosenDevice() is not { } d) { Say("Choose a DVR in the list first."); return; }
        if (MessageBox.Show(this, $"Remove \"{d.Name}\" from the list?", "Prime Video Player", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        _devices.Remove(d); Device.Save(_devices); ListDevices();
    }

    private void Live(VideoTile tile, Camera c, bool sub)
    {
        _originals.Remove(tile); StopRecording(tile);
        StartLive(tile, c.Device.Live(c.Channel, sub), $"{c.Device.Name} - camera {c.Channel}");
    }

    private void Devices_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        if ((Devices.SelectedItem as TreeViewItem)?.Tag is not Camera c) return;
        Live(_selected, c, sub: _side > 2);
        if (_side > 1 && NextFree() is var next) Choose(next);
    }

    private void ShowAll_Click(object sender, RoutedEventArgs e)
    {
        if (ChosenDevice() is not { } d) { Say("Choose a DVR in the list first."); return; }
        var side = d.Channels <= 1 ? 1 : d.Channels <= 4 ? 2 : d.Channels <= 9 ? 3 : 4;
        SetLayout(side);
        for (var i = 0; i < side * side; i++)
            if (i < d.Channels) Live(_tiles[i], new Camera(d, i + 1), sub: side > 1); else _tiles[i].Clear();
        if (d.Channels > 16) Status.Text = "The first 16 cameras are shown.";
    }

    private void Recorded_Click(object sender, RoutedEventArgs e)
    {
        if (ChosenDevice() is not { } d) { Side.SelectedIndex = 1; Say("Add your DVR, then choose it in the list."); return; }
        var channel = (Devices.SelectedItem as TreeViewItem)?.Tag is Camera c ? c.Channel : 1;
        if (Dialogs.Recorded(this, d, channel) is not { } ask) return;
        if (d.Recorded(ask.Channel, ask.From, ask.To) is not { } url) { Say("DVR recordings by date work with Dahua and Hikvision. For others, export the file from the DVR and open it here."); return; }
        _originals.Remove(_selected); StopRecording(_selected);
        _selected.Play(url, $"{d.Name} camera {ask.Channel}  {ask.From:dd-MMM HH:mm}", live: false, ":rtsp-tcp", ":network-caching=1000");
        Apply(_selected);
        Status.Text = "Asking the DVR for the recording ...";
    }
}
