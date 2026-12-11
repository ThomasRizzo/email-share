namespace EmailShare.Services;

public sealed record DisplayMonitor
{
    public required string DeviceName { get; init; }

    public PixelRect Bounds { get; init; }

    public PixelRect WorkArea { get; init; }

    public bool IsPrimary { get; init; }

    public string Label { get; init; } = "";
}

public static class MonitorCatalog
{
    public static IReadOnlyList<DisplayMonitor> All()
    {
        var found = new List<DisplayMonitor>();
        NativeMethods.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (monitor, _, _, _) =>
        {
            var info = Read(monitor);
            if (info is not null)
                found.Add(info);
            return true;
        }, IntPtr.Zero);

        for (var index = 0; index < found.Count; index++)
        {
            var number = index + 1;
            var label = found[index].IsPrimary ? $"Screen {number} (main)" : $"Screen {number}";
            found[index] = found[index] with { Label = label };
        }

        return found;
    }

    public static DisplayMonitor? Resolve(string? deviceName)
    {
        var all = All();
        if (!string.IsNullOrWhiteSpace(deviceName))
        {
            var match = all.FirstOrDefault(monitor =>
                string.Equals(monitor.DeviceName, deviceName, StringComparison.OrdinalIgnoreCase));
            if (match is not null)
                return match;
        }

        return all.FirstOrDefault(monitor => monitor.IsPrimary) ?? all.FirstOrDefault();
    }

    public static DisplayMonitor? FromWindow(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero)
            return Resolve(null);

        var handle = NativeMethods.MonitorFromWindow(hwnd, NativeMethods.MonitorDefaultToNearest);
        if (handle == IntPtr.Zero)
            return Resolve(null);

        var info = Read(handle);
        if (info is null)
            return Resolve(null);

        var known = All().FirstOrDefault(monitor =>
            string.Equals(monitor.DeviceName, info.DeviceName, StringComparison.OrdinalIgnoreCase));
        return known ?? info;
    }

    private static DisplayMonitor? Read(IntPtr handle)
    {
        var info = new NativeMethods.MonitorInfoEx { cbSize = MarshalSize() };
        if (!NativeMethods.GetMonitorInfo(handle, ref info))
            return null;

        return new DisplayMonitor
        {
            DeviceName = info.szDevice?.TrimEnd('\0') ?? "",
            Bounds = NativeMethods.From(info.rcMonitor),
            WorkArea = NativeMethods.From(info.rcWork),
            IsPrimary = (info.dwFlags & NativeMethods.MonitorInfoPrimary) != 0
        };
    }

    private static int MarshalSize() => System.Runtime.InteropServices.Marshal.SizeOf<NativeMethods.MonitorInfoEx>();
}
