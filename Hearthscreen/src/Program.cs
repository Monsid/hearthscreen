namespace Hearthscreen;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        if (args.Any(arg => arg == "--watch"))
        {
            Watcher.Run();
            return;
        }

        Watcher.Ensure();
        var link = args.FirstOrDefault(arg => arg != "--watch" && !arg.StartsWith("hearthscreen:", StringComparison.OrdinalIgnoreCase)) ?? "";
        var browser = DefaultBrowser.Find();
        using var mutex = new Mutex(true, "Monsid.Hearthscreen.Overlay", out var created);
        if (!created)
        {
            Watcher.Wake();
            return;
        }

        Watcher.ClearQuit();
        ApplicationConfiguration.Initialize();
        var overlay = new OverlayForm(link, browser);
        overlay.Warmup();
        var launch = new LaunchForm(overlay);
        launch.Show();
        Application.Run(overlay);
    }
}
