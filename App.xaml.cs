using System.Windows;
using System.Windows.Markup;

namespace LogViewer;

public partial class App : Application
{
    public static void LoadLanguage(string lang)
    {
        var exeDir = AppContext.BaseDirectory;
        var path = System.IO.Path.Combine(exeDir, "Languages", $"{lang}.xaml");

        if (!System.IO.File.Exists(path))
        {
            // Fallback: try without Languages subdirectory
            path = System.IO.Path.Combine(exeDir, $"{lang}.xaml");
        }

        if (!System.IO.File.Exists(path)) return;

        using var stream = System.IO.File.OpenRead(path);
        var rd = (ResourceDictionary)XamlReader.Load(stream);

        Current.Resources.MergedDictionaries.Clear();
        Current.Resources.MergedDictionaries.Add(rd);
    }

    private void App_Startup(object sender, StartupEventArgs e)
    {
        // Load default language from file system
        LoadLanguage("zh");

        var splash = new Window
        {
            WindowStyle = WindowStyle.None,
            ResizeMode = ResizeMode.NoResize,
            Width = 320,
            Height = 120,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            Background = System.Windows.Media.Brushes.White,
            AllowsTransparency = false,
            ShowInTaskbar = false,
            Topmost = true
        };

        var panel = new System.Windows.Controls.StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center
        };

        var titleText = new System.Windows.Controls.TextBlock
        {
            Text = "LogViewer",
            FontSize = 22,
            FontWeight = FontWeights.Bold,
            Foreground = System.Windows.Media.Brushes.Black,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 8)
        };

        var statusText = new System.Windows.Controls.TextBlock
        {
            Text = "Loading...",
            FontSize = 12,
            Foreground = System.Windows.Media.Brushes.Gray,
            HorizontalAlignment = HorizontalAlignment.Center
        };

        panel.Children.Add(titleText);
        panel.Children.Add(statusText);
        splash.Content = panel;
        splash.Show();

        Dispatcher.BeginInvoke(() =>
        {
            var mainWindow = new MainWindow();
            mainWindow.Loaded += (_, _) => splash.Close();
            mainWindow.Show();
        }, System.Windows.Threading.DispatcherPriority.Background);
    }
}
