using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace PrimeVideoPlayer;

internal static class Dialogs
{
    /// <summary>A small form; OK closes it only when <paramref name="check"/> returns no complaint.</summary>
    private static bool Form(Window owner, string title, IEnumerable<(string Label, FrameworkElement Box)> fields, Func<string?> check)
    {
        var panel = new StackPanel { Margin = new Thickness(16) };
        foreach (var (label, box) in fields) { panel.Children.Add(new TextBlock { Text = label, Margin = new Thickness(0, 7, 0, 2) }); panel.Children.Add(box); }
        var ok = new Button { Content = "OK", IsDefault = true, MinWidth = 90 };
        var cancel = new Button { Content = "Cancel", IsCancel = true, MinWidth = 90 };
        panel.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0), Children = { ok, cancel } });
        var w = new Window { Title = title, Owner = owner, Width = 430, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterOwner, ShowInTaskbar = false, Content = panel,
            Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(29, 32, 37)), Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(215, 218, 224)) };
        ok.Click += (_, _) => { if (check() is { } problem) MessageBox.Show(w, problem, title); else w.DialogResult = true; };
        return w.ShowDialog() == true;
    }

    /// <summary>One line of text; null if cancelled or left empty.</summary>
    public static string? Prompt(Window owner, string title, string label, string start)
    {
        var box = new TextBox { Text = start };
        box.Loaded += (_, _) => { box.Focus(); box.SelectAll(); };
        return Form(owner, title, new (string, FrameworkElement)[] { (label, box) }, () => null) && box.Text.Trim().Length > 0 ? box.Text.Trim() : null;
    }

    public static void Text(Window owner, string title, string text)
    {
        var box = new TextBox { Text = text, IsReadOnly = true, Height = 320, TextWrapping = TextWrapping.NoWrap, FontFamily = new System.Windows.Media.FontFamily("Consolas"),
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        Form(owner, title, new (string, FrameworkElement)[] { (title, box) }, () => null);
    }

    public static bool Preferences(Window owner, Settings s)
    {
        var resume = new CheckBox { Content = "Continue long videos from where I stopped", IsChecked = s.Resume, Foreground = System.Windows.Media.Brushes.White };
        var hardware = new CheckBox { Content = "Use the video card for decoding (takes effect next start)", IsChecked = s.HardwareDecoding, Foreground = System.Windows.Media.Brushes.White };
        if (!Form(owner, "Preferences", new (string, FrameworkElement)[] { ("Playback", resume), ("Video", hardware) }, () => null)) return false;
        s.Resume = resume.IsChecked == true; s.HardwareDecoding = hardware.IsChecked == true;
        return true;
    }

    public static bool EditDevice(Window owner, Device d)
    {
        var name = new TextBox { Text = d.Name };
        var brand = new ComboBox { ItemsSource = Enum.GetValues<Brand>(), SelectedItem = d.Brand };
        var host = new TextBox { Text = d.Host };
        var port = new TextBox { Text = d.Port.ToString() };
        var user = new TextBox { Text = d.User };
        var password = new PasswordBox { Password = d.Password() };
        var channels = new TextBox { Text = d.Channels.ToString() };
        var path = new TextBox { Text = d.Path };
        brand.SelectionChanged += (_, _) => path.IsEnabled = (Brand)brand.SelectedItem == Brand.Other;
        path.IsEnabled = d.Brand == Brand.Other;
        var good = Form(owner, "DVR / NVR", new (string, FrameworkElement)[]
        {
            ("Name", name), ("Brand", brand), ("IP address or host name", host), ("RTSP port (usually 554)", port), ("User name", user), ("Password", password),
            ("Number of cameras", channels), ("Address for \"Other\" ({channel} and {sub})", path),
        }, () =>
            host.Text.Trim().Length == 0 || host.Text.Trim().IndexOfAny(new[] { ' ', '/', '@' }) >= 0 ? "Give only the IP address or host name, for example 192.168.1.108"
            : !int.TryParse(port.Text, out var p) || p is < 1 or > 65535 ? "The port is a number from 1 to 65535."
            : !int.TryParse(channels.Text, out var c) || c is < 1 or > 64 ? "Cameras: 1 to 64." : null);
        if (!good) return false;
        d.Name = name.Text.Trim().Length > 0 ? name.Text.Trim() : host.Text.Trim();
        d.Brand = (Brand)brand.SelectedItem; d.Host = host.Text.Trim(); d.Port = int.Parse(port.Text); d.User = user.Text.Trim();
        d.SetPassword(password.Password); d.Channels = int.Parse(channels.Text); d.Path = path.Text.Trim().StartsWith('/') ? path.Text.Trim() : "/" + path.Text.Trim();
        return true;
    }

    private static TimeSpan? Clock(string text) => TimeSpan.TryParseExact(text.Trim(), new[] { @"h\:mm", @"h\:mm\:ss" }, CultureInfo.InvariantCulture, out var t) && t < TimeSpan.FromDays(1) ? t : null;

    public record Asked(int Channel, DateTime From, DateTime To);

    public static Asked? Recorded(Window owner, Device d, int channel)
    {
        var camera = new ComboBox { ItemsSource = Enumerable.Range(1, d.Channels).ToList(), SelectedItem = channel };
        var date = new DatePicker { SelectedDate = DateTime.Today };
        var from = new TextBox { Text = "09:00" };
        var to = new TextBox { Text = "10:00" };
        var good = Form(owner, "Recording on " + d.Name, new (string, FrameworkElement)[] { ("Camera", camera), ("Date", date), ("From (24 hour, e.g. 14:30)", from), ("To", to) },
            () => date.SelectedDate == null ? "Choose the date." : Clock(from.Text) is not { } a || Clock(to.Text) is not { } b ? "Write times like 09:00 or 14:30." : b <= a ? "\"To\" must be later than \"From\"." : null);
        return good ? new Asked((int)camera.SelectedItem, date.SelectedDate!.Value.Date + Clock(from.Text)!.Value, date.SelectedDate!.Value.Date + Clock(to.Text)!.Value) : null;
    }

    public record Cut(TimeSpan? From, TimeSpan? To);

    /// <summary>Which part to save; empty boxes mean the whole recording.</summary>
    public static Cut? Range(Window owner, long lengthMs)
    {
        var from = new TextBox();
        var to = new TextBox();
        TimeSpan? At(TextBox box) => TimeSpan.TryParseExact(box.Text.Trim(), new[] { @"m\:ss", @"mm\:ss", @"h\:mm\:ss" }, CultureInfo.InvariantCulture, out var t) ? t : null;
        var good = Form(owner, "Save recording", new (string, FrameworkElement)[] { ($"From (mm:ss, empty = start). Length {TimeSpan.FromMilliseconds(lengthMs):h\\:mm\\:ss}", from), ("To (mm:ss, empty = end)", to) },
            () => (from.Text.Trim().Length > 0 && At(from) == null) || (to.Text.Trim().Length > 0 && At(to) == null) ? "Write times like 01:30 or 1:05:00." : At(to) is { } b && b <= (At(from) ?? TimeSpan.Zero) ? "\"To\" must be later than \"From\"." : null);
        return good ? new Cut(At(from), At(to)) : null;
    }
}
