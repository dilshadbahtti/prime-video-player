using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms.Integration;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace PrimeVideoPlayer;

/// <summary>A square of the wall: a title bar (click to choose, double-click to enlarge) over the picture.</summary>
public sealed class VideoTile : Border
{
    private readonly System.Windows.Forms.Panel _surface = new() { BackColor = System.Drawing.Color.Black, Dock = System.Windows.Forms.DockStyle.Fill };
    private readonly TextBlock _title = new() { Foreground = Brushes.White, Margin = new Thickness(6, 2, 6, 2), TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly Border _bar;
    private readonly WindowsFormsHost _host;
    private readonly Grid _idle = new() { Background = Brushes.Black };
    private Player? _player;

    public event Action<VideoTile>? Chosen;
    public event Action<VideoTile>? Enlarge;
    public event Action? FullScreen;
    public event Action? MenuAsked;
    public event Action<string[]>? Dropped;
    /// <summary>The simple player shows the picture alone, without title bar and border.</summary>
    public bool Plain { set { _bar.Visibility = value ? Visibility.Collapsed : Visibility.Visible; BorderThickness = new Thickness(value ? 0 : 1); Margin = new Thickness(value ? 0 : 1); } }
    public string Source { get; private set; } = "";
    public string Label { get => _title.Text; set => _title.Text = value; }
    public bool Live { get; private set; }

    public VideoTile()
    {
        BorderThickness = new Thickness(1); Margin = new Thickness(1); BorderBrush = Brushes.Black; Background = Brushes.Black;
        _bar = new Border { Background = new SolidColorBrush(Color.FromRgb(29, 32, 37)), Child = _title, Cursor = Cursors.Hand };
        _bar.MouseLeftButtonDown += (_, e) => { Chosen?.Invoke(this); if (e.ClickCount == 2) Enlarge?.Invoke(this); };
        _host = new WindowsFormsHost { Child = _surface, Visibility = Visibility.Hidden };
        _idle.Children.Add(Logo());
        _idle.MouseLeftButtonDown += (_, _) => Chosen?.Invoke(this);
        _idle.MouseRightButtonUp += (_, _) => MenuAsked?.Invoke();
        var picture = new Grid(); picture.Children.Add(_idle); picture.Children.Add(_host);
        var dock = new DockPanel(); DockPanel.SetDock(_bar, Dock.Top);
        dock.Children.Add(_bar); dock.Children.Add(picture);
        Child = dock;
        _surface.DoubleClick += (_, _) => { Chosen?.Invoke(this); FullScreen?.Invoke(); };
        _surface.MouseDown += (_, _) => Chosen?.Invoke(this);
        _surface.MouseUp += (_, e) => { if (e.Button == System.Windows.Forms.MouseButtons.Right) MenuAsked?.Invoke(); };
        _surface.AllowDrop = true;
        _surface.DragEnter += (_, e) => { if (e.Data?.GetDataPresent(System.Windows.Forms.DataFormats.FileDrop) == true) e.Effect = System.Windows.Forms.DragDropEffects.Copy; };
        _surface.DragDrop += (_, e) => { if (e.Data?.GetData(System.Windows.Forms.DataFormats.FileDrop) is string[] files) Dropped?.Invoke(files); };
        Label = "Empty";
    }

    /// <summary>What an empty screen shows: the app's sign, dimmed.</summary>
    private static UIElement Logo()
    {
        var art = new Grid { Width = 128, Height = 128 };
        art.Children.Add(new Ellipse { Fill = new SolidColorBrush(Color.FromRgb(255, 138, 31)) });
        art.Children.Add(new Ellipse { Margin = new Thickness(9), Fill = new SolidColorBrush(Color.FromRgb(29, 32, 37)) });
        art.Children.Add(new Path { Data = Geometry.Parse("M52,40 L92,64 L52,88 Z"), Fill = Brushes.White });
        var stack = new StackPanel { Opacity = 0.55 };
        stack.Children.Add(art);
        stack.Children.Add(new TextBlock { Text = "Prime Video Player", Foreground = Brushes.White, FontSize = 22, FontWeight = FontWeights.Light, Margin = new Thickness(0, 14, 0, 0), HorizontalAlignment = HorizontalAlignment.Center });
        return new Viewbox { Child = stack, StretchDirection = StretchDirection.DownOnly, Margin = new Thickness(20), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    }

    public Player? Player => _player;
    public void Select(bool on) => BorderBrush = on ? new SolidColorBrush(Color.FromRgb(255, 138, 31)) : Brushes.Black;

    public void Play(string source, string label, bool live, params string[] options)
    {
        _player ??= new Player(_surface.Handle);
        Source = source; Label = label; Live = live;
        _host.Visibility = Visibility.Visible;
        _player.Play(source, options);
    }

    public void Clear() { _player?.Stop(); Source = ""; Label = "Empty"; Live = false; _host.Visibility = Visibility.Hidden; }
    public void Close() { _player?.Dispose(); _player = null; }
}
