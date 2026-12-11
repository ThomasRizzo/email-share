using System.Drawing;
using System.Drawing.Imaging;

namespace EmailShare.Services;

public interface IScreenCapture
{
    byte[] CaptureWindowMonitor(IntPtr foregroundWindow);
}

public sealed class ScreenCapture : IScreenCapture
{
    public byte[] CaptureWindowMonitor(IntPtr foregroundWindow)
    {
        var monitor = MonitorCatalog.FromWindow(foregroundWindow)
            ?? throw new InvalidOperationException("No display was found.");
        var area = monitor.WorkArea.Width > 0 && monitor.WorkArea.Height > 0
            ? monitor.WorkArea
            : monitor.Bounds;
        return Capture(area);
    }

    public static byte[] Capture(PixelRect bounds)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0)
            throw new InvalidOperationException("The display size is not valid.");

        using var bitmap = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format32bppArgb);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.CopyFromScreen(
                bounds.X,
                bounds.Y,
                0,
                0,
                new Size(bounds.Width, bounds.Height),
                CopyPixelOperation.SourceCopy);
        }

        using var stream = new MemoryStream();
        bitmap.Save(stream, ImageFormat.Png);
        return stream.ToArray();
    }
}
