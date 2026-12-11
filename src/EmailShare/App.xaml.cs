using System.Windows;
using System.Windows.Threading;
using EmailShare.Models;
using EmailShare.Services;
using Microsoft.Win32;

namespace EmailShare;

public partial class App : System.Windows.Application
{
    private readonly IAppLog _log = new FileAppLog();
    private readonly SettingsStore _store;
    private readonly IScreenCapture _capture = new ScreenCapture();
    private readonly IEdgeUrlReader _edge;
    private readonly IGmailSender _gmail;

    private SingleInstance? _single;
    private FloaterWindow? _floater;
    private SettingsWindow? _settingsWindow;
    private bool _shareBusy;
    private bool _settingsPending;
    private bool _shuttingDown;

    public App()
    {
        _store = new SettingsStore(SettingsStore.DefaultPath, new DpapiProtector(), _log);
        _edge = new EdgeUrlReader(_log);
        _gmail = new GmailSender(_log);
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;

        _single = new SingleInstance();
        if (!_single.IsFirstInstance)
        {
            SingleInstance.SignalSettings();
            Shutdown();
            return;
        }

        _single.Listen(() => Dispatcher.BeginInvoke(new Action(OpenSettings)));

        var (settings, password) = _store.Load();
        if (!SettingsStore.IsReady(settings, password))
        {
            if (!ShowSettings())
            {
                RequestShutdown();
                return;
            }
        }

        ShowFloater();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _shuttingDown = true;
        SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
        DispatcherUnhandledException -= OnDispatcherUnhandledException;
        _single?.Dispose();
        base.OnExit(e);
    }

    private void ShowFloater()
    {
        var (settings, _) = _store.Load();
        if (_floater is null)
        {
            _floater = new FloaterWindow(StartShare, OpenSettings, RequestShutdown);
            _floater.Closed += (_, _) => RequestShutdown();
        }

        _floater.ApplyPlacement(settings);
        if (!_floater.IsVisible)
            _floater.Show();
    }

    private void RestoreFloater()
    {
        if (_shuttingDown || _floater is null)
            return;

        var (settings, password) = _store.Load();
        if (!SettingsStore.IsReady(settings, password))
            return;

        _floater.ApplyPlacement(settings);
        if (!_floater.IsVisible)
            _floater.Show();
    }

    private void OpenSettings()
    {
        if (_shuttingDown)
            return;
        if (_shareBusy)
        {
            _settingsPending = true;
            return;
        }

        if (_settingsWindow is not null)
        {
            _settingsWindow.Activate();
            return;
        }

        _floater?.Hide();
        ShowSettings();
        RestoreFloater();
    }

    private bool ShowSettings()
    {
        var (settings, password) = _store.Load();
        var window = new SettingsWindow(settings, password, _gmail, TrySaveSettings);
        _settingsWindow = window;
        try
        {
            return window.ShowDialog() == true;
        }
        finally
        {
            _settingsWindow = null;
        }
    }

    private string? TrySaveSettings(AppSettings settings, string? appPassword)
    {
        try
        {
            _store.Save(settings, appPassword);
            StartupRegistration.Apply(settings.StartWithWindows, Environment.ProcessPath, _log);
            return null;
        }
        catch (Exception ex)
        {
            _log.Error("Could not save settings", ex);
            return "Couldn't save the settings. Try again.";
        }
    }

    private async void StartShare()
    {
        if (_shareBusy || _shuttingDown)
            return;

        _shareBusy = true;
        NoticeWindow? splash = null;
        try
        {
            var foreground = ForegroundTracker.CurrentOutsideThisProcess();
            _floater?.Hide();
            await Task.Delay(50);
            _ = NativeMethods.DwmFlush();
            await Task.Delay(80);

            byte[] png;
            try
            {
                png = await Task.Run(() => _capture.CaptureWindowMonitor(foreground));
            }
            catch (Exception ex)
            {
                _log.Error("Screenshot failed", ex);
                NoticeWindow.ShowMessage("Couldn't take a picture of the screen. Try again.");
                return;
            }

            var pageTask = Task.Run(() => _edge.Read(foreground));
            if (await Task.WhenAny(pageTask, Task.Delay(300)) != pageTask && !_shuttingDown)
                splash = NoticeWindow.ShowSplash("One moment…");

            EdgePage page;
            try
            {
                page = await pageTask;
            }
            catch (Exception ex)
            {
                _log.Error("Edge address read failed", ex);
                page = new EdgePage(null, null, ForegroundTracker.TitleOf(foreground));
            }
            finally
            {
                CloseSplash(splash);
                splash = null;
            }

            var (settings, password) = _store.Load();
            if (!SettingsStore.IsReady(settings, password) || password is null)
            {
                NoticeWindow.ShowMessage("Email Share needs settings before it can send. Ask a family member to open Settings.");
                return;
            }

            var prompt = SharePrompt.Build(settings.RecipientName, page);
            var confirm = new ConfirmWindow(prompt, png, () => SendShare(settings, password, page, png));
            DialogPlacement.Prepare(confirm, MonitorCatalog.FromWindow(foreground));
            confirm.ShowDialog();
        }
        catch (Exception ex)
        {
            _log.Error("Share failed", ex);
            NoticeWindow.ShowMessage("Something went wrong. Ask a family member to check Email Share.");
        }
        finally
        {
            CloseSplash(splash);
            _shareBusy = false;
            RestoreFloater();
            if (_settingsPending && !_shuttingDown)
            {
                _settingsPending = false;
                OpenSettings();
            }
        }
    }

    private Task SendShare(AppSettings settings, string password, EdgePage page, byte[] png)
    {
        var message = EmailComposer.Compose(
            settings.ToAddress,
            settings.RecipientName,
            WindowsUser.DisplayName(),
            page,
            png,
            DateTimeOffset.Now);
        return _gmail.SendAsync(message, settings.FromAddress, password, CancellationToken.None);
    }

    private static void CloseSplash(NoticeWindow? splash)
    {
        if (splash is null)
            return;

        try
        {
            splash.Close();
        }
        catch (InvalidOperationException)
        {
        }
    }

    private void OnDisplaySettingsChanged(object? sender, EventArgs e)
    {
        Dispatcher.BeginInvoke(new Action(() =>
        {
            if (_floater is { IsVisible: true })
                _floater.ApplyPlacement(_store.Load().Settings);
        }));
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs args)
    {
        _log.Error("Unexpected error", args.Exception);
        args.Handled = true;
        if (_shuttingDown)
            return;

        try
        {
            NoticeWindow.ShowMessage("Something went wrong. Ask a family member to check Email Share.");
        }
        catch (Exception ex)
        {
            _log.Error("Could not show the error window", ex);
        }
    }

    private void RequestShutdown()
    {
        if (_shuttingDown)
            return;

        _shuttingDown = true;
        Shutdown();
    }
}
