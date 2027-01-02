namespace Hearthscreen;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        var browser = DefaultBrowser.Find();
        using var mutex = new Mutex(true, "Monsid.Hearthscreen.Overlay", out var created);
        if (!created)
        {
            return;
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new OverlayForm(args.Length > 0 ? args[0] : "", browser));
    }
}
