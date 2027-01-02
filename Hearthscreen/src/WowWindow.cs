using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace Hearthscreen;

internal static class WowWindow
{
    public const uint SwpNoSize = 0x0001;
    public const uint SwpNoMove = 0x0002;
    public const uint SwpNoActivate = 0x0010;
    public const uint GaRoot = 2;
    public const int GwlExStyle = -20;
    public const int WsExLayered = 0x00080000;
    public const uint LwaAlpha = 2;

    public static readonly IntPtr HwndTopmost = new(-1);
    public static readonly IntPtr HwndNotTopmost = new(-2);

    public static IntPtr Find(out uint processId)
    {
        IntPtr found = IntPtr.Zero;
        uint foundPid = 0;
        var bestArea = 0;

        EnumWindows((hwnd, _) =>
        {
            if (!IsWindowVisible(hwnd))
            {
                return true;
            }

            GetWindowThreadProcessId(hwnd, out var pid);
            if (pid == 0)
            {
                return true;
            }

            string name;
            try
            {
                using var process = Process.GetProcessById((int)pid);
                name = process.ProcessName;
            }
            catch
            {
                return true;
            }

            var title = ReadTitle(hwnd);
            if (!IsWow(name, title))
            {
                return true;
            }

            if (GetWindow(hwnd, 4) != IntPtr.Zero)
            {
                return true;
            }

            GetWindowRect(hwnd, out var rect);
            var area = Math.Max(0, rect.Right - rect.Left) * Math.Max(0, rect.Bottom - rect.Top);
            if (area >= bestArea)
            {
                bestArea = area;
                found = hwnd;
                foundPid = pid;
            }

            return true;
        }, IntPtr.Zero);

        processId = foundPid;
        return found;
    }

    public static bool IsWowForeground(IntPtr overlay, IntPtr wow, uint wowPid)
    {
        var foreground = GetForegroundWindow();
        if (foreground == IntPtr.Zero)
        {
            return false;
        }

        if (foreground == overlay || foreground == wow)
        {
            return true;
        }

        var root = GetAncestor(foreground, GaRoot);
        if (root == overlay || root == wow)
        {
            return true;
        }

        GetWindowThreadProcessId(foreground, out var pid);
        return pid != 0 && (pid == wowPid || pid == (uint)Environment.ProcessId);
    }

    private static bool IsWow(string processName, string title)
    {
        if (processName.Equals("Wow", StringComparison.OrdinalIgnoreCase)
            || processName.Equals("WowClassic", StringComparison.OrdinalIgnoreCase)
            || processName.Equals("Wow-64", StringComparison.OrdinalIgnoreCase)
            || processName.Equals("WowClassic-64", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return processName.Contains("wow", StringComparison.OrdinalIgnoreCase)
            && title.Contains("Warcraft", StringComparison.OrdinalIgnoreCase);
    }

    private static string ReadTitle(IntPtr hwnd)
    {
        var length = GetWindowTextLength(hwnd);
        if (length <= 0)
        {
            return "";
        }

        var buffer = new StringBuilder(length + 1);
        _ = GetWindowText(hwnd, buffer, buffer.Capacity);
        return buffer.ToString();
    }

    public delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    public struct Rect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [DllImport("user32.dll")]
    public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll")]
    public static extern bool IsWindowVisible(IntPtr hwnd);

    [DllImport("user32.dll")]
    public static extern bool IsWindow(IntPtr hwnd);

    [DllImport("user32.dll")]
    public static extern bool IsIconic(IntPtr hwnd);

    [DllImport("user32.dll")]
    public static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint processId);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern int GetWindowText(IntPtr hwnd, StringBuilder text, int count);

    [DllImport("user32.dll")]
    public static extern int GetWindowTextLength(IntPtr hwnd);

    [DllImport("user32.dll")]
    public static extern bool GetWindowRect(IntPtr hwnd, out Rect rect);

    [DllImport("user32.dll")]
    public static extern IntPtr GetWindow(IntPtr hwnd, uint command);

    [DllImport("user32.dll")]
    public static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    public static extern IntPtr GetAncestor(IntPtr hwnd, uint flags);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    public static extern IntPtr GetWindowLongPtr(IntPtr hwnd, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    public static extern IntPtr SetWindowLongPtr(IntPtr hwnd, int index, IntPtr value);

    [DllImport("user32.dll")]
    public static extern bool SetLayeredWindowAttributes(IntPtr hwnd, uint colorKey, byte alpha, uint flags);

    [DllImport("user32.dll")]
    public static extern bool GetCursorPos(out CursorPoint point);

    [StructLayout(LayoutKind.Sequential)]
    public struct CursorPoint
    {
        public int X;
        public int Y;
    }

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool SetWindowPos(IntPtr hwnd, IntPtr insertAfter, int x, int y, int cx, int cy, uint flags);
}
