namespace EmailShare.Models;

public enum ScreenCorner
{
    TopLeft,
    TopRight,
    BottomLeft,
    BottomRight
}

public sealed class AppSettings
{
    public string FromAddress { get; set; } = "";

    public string ToAddress { get; set; } = "";

    public string RecipientName { get; set; } = "";

    public ScreenCorner Corner { get; set; } = ScreenCorner.BottomRight;

    /// <summary>Windows display device name, such as \\.\DISPLAY1. Null uses the main screen.</summary>
    public string? MonitorDeviceName { get; set; }

    public bool StartWithWindows { get; set; } = true;
}
