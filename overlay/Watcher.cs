using System.Diagnostics;

namespace Hearthscreen;

internal static class Watcher
{
    private const string WatchMutex = "Monsid.Hearthscreen.Watch";
    private const string OverlayMutex = "Monsid.Hearthscreen.Overlay";

    public static void Run()
    {
        using var mutex = new Mutex(true, WatchMutex, out var created);
        if (!created)
        {
            return;
        }

        var exe = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(exe))
        {
            return;
        }

        var flag = QuitFlag();
        while (true)
        {
            Thread.Sleep(1000);
            var wow = FindWow();
            if (wow == null)
            {
                try
                {
                    if (File.Exists(flag))
                    {
                        File.Delete(flag);
                    }
                }
                catch
                {
                    // The next launch still works if the flag stays.
                }

                continue;
            }

            if (UserClosedThisSession(flag, wow.Id) || OverlayRunning())
            {
                continue;
            }

            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = exe,
                    WorkingDirectory = Path.GetDirectoryName(exe) ?? "",
                    UseShellExecute = false,
                });
            }
            catch
            {
                // Try again on the next tick.
            }
        }
    }

    public static void Ensure()
    {
        try
        {
            InstallShortcut();
            RegisterProtocol();
        }
        catch
        {
            // The running helper still starts Hearthscreen for this session.
        }

        bool watcherRunning;
        using (var probe = new Mutex(true, WatchMutex, out var created))
        {
            watcherRunning = !created;
        }

        if (watcherRunning)
        {
            return;
        }

        var exe = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(exe))
        {
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = exe,
                Arguments = "--watch",
                WorkingDirectory = Path.GetDirectoryName(exe) ?? "",
                UseShellExecute = false,
                CreateNoWindow = true,
            });
        }
        catch
        {
            // Opening WoW will not auto-start until the helper can launch.
        }
    }

    public static string QuitFlag()
    {
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Hearthscreen", "user-quit");
    }

    public static string WakeFlag()
    {
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Hearthscreen", "wake");
    }

    public static void Wake()
    {
        try
        {
            var flag = WakeFlag();
            Directory.CreateDirectory(Path.GetDirectoryName(flag)!);
            File.WriteAllText(flag, "1");
        }
        catch
        {
            // The running window stays as it is.
        }
    }

    public static void ClearQuit()
    {
        try
        {
            var flag = QuitFlag();
            if (File.Exists(flag))
            {
                File.Delete(flag);
            }
        }
        catch
        {
            // A later start can still replace it.
        }
    }

    public static void RegisterProtocol()
    {
        var exe = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(exe))
        {
            return;
        }

        using var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Classes\hearthscreen");
        key?.SetValue("", "URL:Hearthscreen");
        key?.SetValue("URL Protocol", "");
        using var command = key?.CreateSubKey(@"shell\open\command");
        command?.SetValue("", "\"" + exe + "\" \"%1\"");
    }

    private static void InstallShortcut()
    {
        var exe = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(exe))
        {
            return;
        }

        var startup = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Hearthscreen.lnk");
        var dir = Path.GetDirectoryName(exe) ?? "";
        var command =
            "$s=(New-Object -ComObject WScript.Shell).CreateShortcut(" + Ps(startup) + ");" +
            "$s.TargetPath=" + Ps(exe) + ";" +
            "$s.Arguments='--watch';" +
            "$s.WorkingDirectory=" + Ps(dir) + ";" +
            "$s.WindowStyle=7;" +
            "$s.Save()";
        Process.Start(new ProcessStartInfo
        {
            FileName = "powershell",
            Arguments = "-NoProfile -WindowStyle Hidden -Command " + command,
            CreateNoWindow = true,
            UseShellExecute = false,
        });
    }

    private static string Ps(string text)
    {
        return "'" + text.Replace("'", "''") + "'";
    }

    private static Process? FindWow()
    {
        foreach (var name in new[] { "Wow", "WowClassic", "Wow-64", "WowClassic-64" })
        {
            var found = Process.GetProcessesByName(name);
            if (found.Length > 0)
            {
                return found[0];
            }
        }

        return null;
    }

    private static bool UserClosedThisSession(string flag, int wowPid)
    {
        try
        {
            if (!File.Exists(flag))
            {
                return false;
            }

            var text = File.ReadAllText(flag).Trim();
            return text == "quit" || text == wowPid.ToString();
        }
        catch
        {
            return false;
        }
    }

    private static bool OverlayRunning()
    {
        using var probe = new Mutex(true, OverlayMutex, out var created);
        return !created;
    }
}
