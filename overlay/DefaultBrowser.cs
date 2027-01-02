using Microsoft.Win32;

namespace Hearthscreen;

internal sealed class DefaultBrowser
{
    public string Name { get; private init; } = "Browser";
    public string? Executable { get; private init; }
    public bool IsEdge { get; private init; }

    public static DefaultBrowser Find()
    {
        var progId = Read(@"Software\Microsoft\Windows\Shell\Associations\UrlAssociations\https\UserChoice", "ProgId")
            ?? Read(@"Software\Microsoft\Windows\Shell\Associations\UrlAssociations\http\UserChoice", "ProgId");
        var command = Command(progId);
        var exe = Exe(command);
        var edge = IsEdgeProg(progId) || exe.EndsWith("msedge.exe", StringComparison.OrdinalIgnoreCase);
        return new DefaultBrowser
        {
            Name = NameOf(progId, exe, edge),
            Executable = exe.Length == 0 ? null : exe,
            IsEdge = edge,
        };
    }

    private static string NameOf(string? progId, string exe, bool edge)
    {
        if (edge)
        {
            return "Edge";
        }

        var id = progId ?? "";
        if (id.Contains("Chrome", StringComparison.OrdinalIgnoreCase) || exe.Contains("chrome", StringComparison.OrdinalIgnoreCase))
        {
            return "Chrome";
        }

        if (id.Contains("Firefox", StringComparison.OrdinalIgnoreCase) || exe.Contains("firefox", StringComparison.OrdinalIgnoreCase))
        {
            return "Firefox";
        }

        if (id.Contains("Brave", StringComparison.OrdinalIgnoreCase))
        {
            return "Brave";
        }

        if (id.Contains("Opera", StringComparison.OrdinalIgnoreCase))
        {
            return "Opera";
        }

        return "Browser";
    }

    private static bool IsEdgeProg(string? progId)
    {
        return progId != null && progId.StartsWith("MSEdge", StringComparison.OrdinalIgnoreCase);
    }

    private static string? Command(string? progId)
    {
        if (string.IsNullOrWhiteSpace(progId))
        {
            return null;
        }

        var path = progId + @"\shell\open\command";
        return ReadLocal(path, null) ?? ReadClasses(path);
    }

    private static string? Read(string path, string name)
    {
        using var key = Registry.CurrentUser.OpenSubKey(path);
        return key?.GetValue(name) as string;
    }

    private static string? ReadLocal(string path, string? name)
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Software\Classes\" + path);
        return key?.GetValue(name) as string;
    }

    private static string? ReadClasses(string path)
    {
        using var key = Registry.ClassesRoot.OpenSubKey(path);
        return key?.GetValue(null) as string;
    }

    private static string Exe(string? command)
    {
        if (string.IsNullOrWhiteSpace(command))
        {
            return "";
        }

        command = command.Trim();
        if (command.StartsWith('"'))
        {
            var end = command.IndexOf('"', 1);
            return end > 1 ? command[1..end] : "";
        }

        var space = command.IndexOf(' ');
        return space > 0 ? command[..space] : command;
    }
}
