using System.Diagnostics;
using System.Text;

namespace EmailShare.Services;

public static class ForegroundTracker
{
    public static IntPtr CurrentOutsideThisProcess()
    {
        var foreground = NativeMethods.GetForegroundWindow();
        if (foreground != IntPtr.Zero && !BelongsToCurrentProcess(foreground))
            return foreground;

        IntPtr found = IntPtr.Zero;
        NativeMethods.EnumWindows((hwnd, _) =>
        {
            if (!NativeMethods.IsWindowVisible(hwnd) || NativeMethods.IsCloaked(hwnd))
                return true;
            if (BelongsToCurrentProcess(hwnd))
                return true;
            if (TitleOf(hwnd).Length == 0)
                return true;

            found = hwnd;
            return false;
        }, IntPtr.Zero);
        return found;
    }

    public static bool IsEdgeBrowser(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero || !NativeMethods.IsWindowVisible(hwnd) || NativeMethods.IsCloaked(hwnd))
            return false;

        if (!TitleCleanup.IsEdgeWindowTitle(TitleOf(hwnd)))
            return false;

        return IsMsEdgeProcess(hwnd);
    }

    public static IntPtr FindTopmostEdge()
    {
        IntPtr found = IntPtr.Zero;
        NativeMethods.EnumWindows((hwnd, _) =>
        {
            if (!IsEdgeBrowser(hwnd))
                return true;

            found = hwnd;
            return false;
        }, IntPtr.Zero);
        return found;
    }

    public static string TitleOf(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero)
            return "";

        var buffer = new StringBuilder(1024);
        _ = NativeMethods.GetWindowText(hwnd, buffer, buffer.Capacity);
        return buffer.ToString().Trim();
    }

    private static bool BelongsToCurrentProcess(IntPtr hwnd)
    {
        _ = NativeMethods.GetWindowThreadProcessId(hwnd, out var processId);
        return processId == (uint)Environment.ProcessId;
    }

    private static bool IsMsEdgeProcess(IntPtr hwnd)
    {
        _ = NativeMethods.GetWindowThreadProcessId(hwnd, out var processId);
        if (processId == 0)
            return false;

        try
        {
            using var process = Process.GetProcessById((int)processId);
            return process.ProcessName.Equals("msedge", StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return false;
        }
    }
}
