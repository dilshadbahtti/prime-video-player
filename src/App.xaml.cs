namespace PrimeVideoPlayer;

public partial class App : System.Windows.Application
{
    public App() => DispatcherUnhandledException += (_, e) =>
    {
        // a failed action is reported; the cameras and files keep running
        System.Windows.MessageBox.Show(e.Exception.Message, "Prime Video Player");
        e.Handled = true;
    };
}
