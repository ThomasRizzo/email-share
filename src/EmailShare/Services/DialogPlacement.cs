using System.Windows;
using System.Windows.Interop;

namespace EmailShare.Services;

internal static class DialogPlacement
{
    public static void Prepare(Window window, DisplayMonitor? monitor)
    {
        if (monitor is null)
        {
            window.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            return;
        }

        window.Opacity = 0;
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        PlaceApproximate(window, monitor);
        window.SourceInitialized += (_, _) =>
        {
            var dpi = NativeMethods.DpiFor(monitor.Bounds);
            var screenHeight = monitor.Bounds.Height * 96.0 / dpi;
            window.MaxHeight = Math.Max(320, screenHeight * 0.92);
        };
        window.ContentRendered += (_, _) =>
        {
            try
            {
                Center(window, monitor);
            }
            finally
            {
                window.Opacity = 1;
            }
        };
    }

    private static void PlaceApproximate(Window window, DisplayMonitor monitor)
    {
        var dpi = Math.Max(96, NativeMethods.DpiFor(monitor.Bounds));
        var width = double.IsNaN(window.Width) || window.Width <= 0 ? 720 : window.Width;
        var height = double.IsNaN(window.Height) || window.Height <= 0 ? 700 : window.Height;
        var originX = monitor.Bounds.X * 96.0 / dpi;
        var originY = monitor.Bounds.Y * 96.0 / dpi;
        var screenWidth = monitor.Bounds.Width * 96.0 / dpi;
        var screenHeight = monitor.Bounds.Height * 96.0 / dpi;
        window.Left = originX + Math.Max(0, (screenWidth - width) / 2);
        window.Top = originY + Math.Max(0, (screenHeight - height) / 2);
    }

    private static void Center(Window window, DisplayMonitor monitor)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero)
            return;

        NativeMethods.GetWindowRect(hwnd, out var rect);
        var width = Math.Max(1, rect.Right - rect.Left);
        var height = Math.Max(1, rect.Bottom - rect.Top);
        var x = monitor.Bounds.X + Math.Max(0, (monitor.Bounds.Width - width) / 2);
        var y = monitor.Bounds.Y + Math.Max(0, (monitor.Bounds.Height - height) / 2);
        var insertAfter = window.Topmost ? NativeMethods.HwndTopmost : NativeMethods.HwndTop;
        NativeMethods.SetWindowPos(hwnd, insertAfter, x, y, width, height, NativeMethods.SwpShowWindow);
    }
}
