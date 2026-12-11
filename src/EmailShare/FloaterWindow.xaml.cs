using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using EmailShare.Models;
using EmailShare.Services;

namespace EmailShare;

public partial class FloaterWindow : Window
{
    private readonly Action _share;
    private readonly Action _openSettings;
    private readonly Action _exit;
    private const double RestingOpacity = 0.25;

    private AppSettings _placement = new();
    private bool _pinning;

    public FloaterWindow(Action share, Action openSettings, Action exit)
    {
        _share = share;
        _openSettings = openSettings;
        _exit = exit;
        InitializeComponent();
        if (ShareButton.ContextMenu is not null)
            ShareButton.ContextMenu.Closed += (_, _) => ShowRestingOpacity();
        SystemParameters.StaticPropertyChanged += OnSystemParametersChanged;
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
    }

    public void ApplyPlacement(AppSettings settings)
    {
        _placement = new AppSettings
        {
            Corner = settings.Corner,
            MonitorDeviceName = settings.MonitorDeviceName
        };
        Pin();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var hwnd = new WindowInteropHelper(this).Handle;
        // The click must leave the browser in front, so the address we read is the page they were on.
        var style = NativeMethods.GetWindowLongPtr(hwnd, NativeMethods.GwlExStyle).ToInt64();
        style |= NativeMethods.WsExNoActivate | NativeMethods.WsExToolWindow;
        _ = NativeMethods.SetWindowLongPtr(hwnd, NativeMethods.GwlExStyle, new IntPtr(style));
        HwndSource.FromHwnd(hwnd)?.AddHook(WndProc);
        Pin();
        ShowRestingOpacity();
    }

    protected override void OnClosed(EventArgs e)
    {
        SystemParameters.StaticPropertyChanged -= OnSystemParametersChanged;
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
        base.OnClosed(e);
    }

    private void Pin()
    {
        if (_pinning)
            return;

        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero)
            return;

        var monitor = MonitorCatalog.Resolve(_placement.MonitorDeviceName);
        if (monitor is null)
            return;

        _pinning = true;
        try
        {
            NativeMethods.GetWindowRect(hwnd, out var rect);
            var width = Math.Max(1, rect.Right - rect.Left);
            var height = Math.Max(1, rect.Bottom - rect.Top);
            var dpi = NativeMethods.GetDpiForWindow(hwnd);
            if (dpi == 0)
                dpi = 96;
            var margin = (int)Math.Round(CornerPlacement.MarginDip * dpi / 96.0);
            var position = CornerPlacement.Place(monitor.WorkArea, _placement.Corner, width, margin);
            NativeMethods.SetWindowPos(
                hwnd,
                NativeMethods.HwndTopmost,
                position.X,
                position.Y,
                0,
                0,
                NativeMethods.SwpNoSize | NativeMethods.SwpNoActivate | NativeMethods.SwpShowWindow);
        }
        finally
        {
            _pinning = false;
        }
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == NativeMethods.WmMouseActivate)
        {
            handled = true;
            return new IntPtr(NativeMethods.MaNoActivate);
        }

        if (msg == NativeMethods.WmDpiChanged)
            Pin();

        return IntPtr.Zero;
    }

    private void Floater_MouseEnter(object sender, MouseEventArgs e) => Opacity = 1;

    private void Floater_MouseLeave(object sender, MouseEventArgs e) => ShowRestingOpacity();

    private void Menu_Opening(object sender, RoutedEventArgs e) => Opacity = 1;

    private void ShowRestingOpacity()
    {
        Opacity = ShareButton.ContextMenu is { IsOpen: true } ? 1 : RestingOpacity;
    }

    private void Share_MouseUp(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left)
            return;

        e.Handled = true;
        _share();
    }

    private void Settings_Click(object sender, RoutedEventArgs e) => _openSettings();

    private void Exit_Click(object sender, RoutedEventArgs e) => _exit();

    private void OnSystemParametersChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SystemParameters.HighContrast))
            Pin();
    }

    private void OnDisplaySettingsChanged(object? sender, EventArgs e) =>
        Dispatcher.BeginInvoke(new Action(Pin));
}
