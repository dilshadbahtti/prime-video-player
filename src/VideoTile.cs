using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms.Integration;
using System.Windows.Input;
using System.Windows.Media;

namespace PrimeVideoPlayer;

/// <summary>A square of the wall: a title bar (click to choose, double-click to enlarge) over the picture.</summary>
public sealed class VideoTile : Border
{
    private readonly System.Windows.Forms.Panel _surface = new() { BackColor = System.Drawing.Color.Black, Dock = System.Windows.Forms.DockStyle.Fill };
    private readonly TextBlock _title = new() { Foreground = Brushes.White, Margin = new Thickness(6, 2, 6, 2), TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly Border _bar;
    private Player? _player;

    public event Action<VideoTile>? Chosen;
    public event Action<VideoTile>? Enlarge;
    public event Action? FullScreen;
    public event Action<string[]>? Dropped;
    /// <summary>The simple player shows the picture alone, without title bar and border.</summary>
    public bool Plain { set { _bar.Visibility = value ? Visibility.Collapsed : Visibility.Visible; BorderThickness = new Thickness(value ? 0 : 2); Margin = new Thickness(value ? 0 : 1); } }
    public string Source { get; private set; } = "";
    public string Label { get => _title.Text; set => _title.Text = value; }
    public bool Live { get; private set; }

    public VideoTile()
    {
        BorderThickness = new Thickness(2); Margin = new Thickness(1); BorderBrush = Brushes.Black; Background = Brushes.Black;
        _bar = new Border { Background = new SolidColorBrush(Color.FromRgb(36, 40, 48)), Child = _title, Cursor = Cursors.Hand };
        _bar.MouseLeftButtonDown += (_, e) => { Chosen?.Invoke(this); if (e.ClickCount == 2) Enlarge?.Invoke(this); };
        var dock = new DockPanel(); DockPanel.SetDock(_bar, Dock.Top);
        dock.Children.Add(_bar); dock.Children.Add(new WindowsFormsHost { Child = _surface });
        Child = dock;
        _surface.DoubleClick += (_, _) => { Chosen?.Invoke(this); FullScreen?.Invoke(); };
        _surface.MouseDown += (_, _) => Chosen?.Invoke(this);
        _surface.AllowDrop = true;
        _surface.DragEnter += (_, e) => { if (e.Data?.GetDataPresent(System.Windows.Forms.DataFormats.FileDrop) == true) e.Effect = System.Windows.Forms.DragDropEffects.Copy; };
        _surface.DragDrop += (_, e) => { if (e.Data?.GetData(System.Windows.Forms.DataFormats.FileDrop) is string[] files) Dropped?.Invoke(files); };
        Label = "Empty";
    }

    public Player? Player => _player;
    public void Select(bool on) => BorderBrush = on ? Brushes.Orange : Brushes.Black;

    public void Play(string source, string label, bool live, params string[] options)
    {
        _player ??= new Player(_surface.Handle);
        Source = source; Label = label; Live = live;
        _player.Play(source, options);
    }

    public void Clear() { _player?.Stop(); Source = ""; Label = "Empty"; Live = false; _surface.Invalidate(); }
    public void Close() { _player?.Dispose(); _player = null; }
}
