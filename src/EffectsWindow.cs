using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PrimeVideoPlayer;

/// <summary>Equalizer, picture adjustment and sound/subtitle timing. Every change is seen at once.</summary>
internal sealed class EffectsWindow : Window
{
    private static readonly string[] BandNames = { "60", "170", "310", "600", "1K", "3K", "6K", "12K", "14K", "16K" };
    private static Brush Colour(byte r, byte g, byte b) => new SolidColorBrush(Color.FromRgb(r, g, b));

    public EffectsWindow(Window owner, Effects e, Action changed)
    {
        Owner = owner; Title = "Effects and filters"; Width = 520; SizeToContent = SizeToContent.Height; ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Colour(29, 32, 37); Foreground = Colour(215, 218, 224);

        // ---- equalizer
        var eqOn = Check("Enable equalizer", e.Equalizer);
        var presets = new ComboBox { ItemsSource = Vlc.EqualizerPresets(), Width = 170, Margin = new Thickness(12, 0, 0, 0) };
        var bars = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
        var preamp = Upright(-20, 20, e.Preamp);
        var bands = Enumerable.Range(0, 10).Select(i => Upright(-20, 20, e.Bands[i])).ToArray();
        bars.Children.Add(Column(preamp, "Preamp"));
        for (var i = 0; i < 10; i++) bars.Children.Add(Column(bands[i], BandNames[i]));
        var filling = false;
        void Sound()
        {
            if (filling) return;
            e.Equalizer = eqOn.IsChecked == true; e.Preamp = (float)preamp.Value; e.Bands = bands.Select(b => (float)b.Value).ToArray(); changed();
        }
        eqOn.Click += (_, _) => Sound();
        preamp.ValueChanged += (_, _) => Sound();
        foreach (var b in bands) b.ValueChanged += (_, _) => Sound();
        presets.SelectionChanged += (_, _) =>
        {
            var (p, values) = Vlc.Preset(presets.SelectedIndex);
            filling = true; preamp.Value = p; for (var i = 0; i < 10; i++) bands[i].Value = values[i]; filling = false;
            eqOn.IsChecked = true; Sound();
        };
        var sound = new StackPanel { Margin = new Thickness(14), Children = { new StackPanel { Orientation = Orientation.Horizontal, Children = { eqOn, presets } }, bars } };

        // ---- picture
        var picture = new StackPanel { Margin = new Thickness(14) };
        var adjustOn = Check("Enable picture adjustment", e.Adjust);
        picture.Children.Add(adjustOn);
        var sliders = new List<(Slider Box, double Normal)>();
        void Line(string name, double min, double max, double value, double normal, Action<float> set)
        {
            var s = new Slider { Minimum = min, Maximum = max, Value = value, Width = 330, IsMoveToPointEnabled = true, VerticalAlignment = VerticalAlignment.Center };
            sliders.Add((s, normal));
            s.ValueChanged += (_, _) => { set((float)s.Value); e.Adjust = true; adjustOn.IsChecked = true; changed(); };
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
            row.Children.Add(new TextBlock { Text = name, Width = 90, VerticalAlignment = VerticalAlignment.Center }); row.Children.Add(s);
            picture.Children.Add(row);
        }
        Line("Brightness", 0, 2, e.Brightness, 1, v => e.Brightness = v);
        Line("Contrast", 0, 2, e.Contrast, 1, v => e.Contrast = v);
        Line("Saturation", 0, 3, e.Saturation, 1, v => e.Saturation = v);
        Line("Gamma", 0.1, 4, e.Gamma, 1, v => e.Gamma = v);
        Line("Hue", -180, 180, e.Hue, 0, v => e.Hue = v);
        adjustOn.Click += (_, _) => { e.Adjust = adjustOn.IsChecked == true; changed(); };
        var reset = new Button { Content = "Reset", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 12, 0, 0) };
        reset.Click += (_, _) => { foreach (var (s, normal) in sliders) s.Value = normal; e.Adjust = false; adjustOn.IsChecked = false; changed(); };
        picture.Children.Add(reset);

        // ---- timing
        var timing = new StackPanel { Margin = new Thickness(14) };
        void Delay(string name, int value, Action<int> set)
        {
            var text = new TextBlock { Width = 80, VerticalAlignment = VerticalAlignment.Center, Text = value + " ms" };
            var now = value;
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
            row.Children.Add(new TextBlock { Text = name, Width = 120, VerticalAlignment = VerticalAlignment.Center });
            void Step(string label, int by) { var b = new Button { Content = label }; b.Click += (_, _) => { now = by == 0 ? 0 : now + by; text.Text = now + " ms"; set(now); changed(); }; row.Children.Add(b); }
            Step("− 100", -100); row.Children.Add(text); Step("+ 100", 100); Step("0", 0);
            timing.Children.Add(row);
        }
        Delay("Sound delay", e.AudioDelayMs, v => e.AudioDelayMs = v);
        Delay("Subtitle delay", e.SubtitleDelayMs, v => e.SubtitleDelayMs = v);

        var tabs = new TabControl { Margin = new Thickness(6) };
        tabs.Items.Add(new TabItem { Header = "Equalizer", Content = sound });
        tabs.Items.Add(new TabItem { Header = "Picture", Content = picture });
        tabs.Items.Add(new TabItem { Header = "Synchronisation", Content = timing });
        Content = tabs;
    }

    private static CheckBox Check(string text, bool on) => new() { Content = text, IsChecked = on, Foreground = Colour(215, 218, 224), VerticalAlignment = VerticalAlignment.Center };

    // an upright slider: the app's flat slider lies down, so it is turned
    private static Slider Upright(double min, double max, double value) => new()
    {
        Minimum = min, Maximum = max, Value = value, Width = 130, IsMoveToPointEnabled = true, LayoutTransform = new RotateTransform(-90),
    };

    private static UIElement Column(Slider s, string name) => new StackPanel
    {
        Width = 42,
        Children = { s, new TextBlock { Text = name, HorizontalAlignment = HorizontalAlignment.Center, FontSize = 11, Foreground = Colour(133, 139, 150) } },
    };
}
