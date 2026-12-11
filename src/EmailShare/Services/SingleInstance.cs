namespace EmailShare.Services;

public sealed class SingleInstance : IDisposable
{
    public const string MutexName = @"Local\EmailShare.SingleInstance";

    public const string SettingsEventName = @"Local\EmailShare.ShowSettings";

    private readonly Mutex _mutex;
    private readonly EventWaitHandle? _settingsEvent;
    private readonly CancellationTokenSource _cts = new();
    private readonly bool _ownsMutex;

    public SingleInstance()
    {
        _mutex = new Mutex(false, MutexName);
        try
        {
            _ownsMutex = _mutex.WaitOne(0);
        }
        catch (AbandonedMutexException)
        {
            _ownsMutex = true;
        }

        IsFirstInstance = _ownsMutex;
        if (IsFirstInstance)
            _settingsEvent = new EventWaitHandle(false, EventResetMode.AutoReset, SettingsEventName);
    }

    public bool IsFirstInstance { get; }

    public static void SignalSettings()
    {
        try
        {
            using var handle = EventWaitHandle.OpenExisting(SettingsEventName);
            handle.Set();
        }
        catch (WaitHandleCannotBeOpenedException)
        {
        }
    }

    public void Listen(Action onSettingsRequested)
    {
        if (_settingsEvent is null)
            return;

        var handle = _settingsEvent;
        var token = _cts.Token;
        var thread = new Thread(() =>
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    if (handle.WaitOne(500))
                        onSettingsRequested();
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
            }
        })
        {
            IsBackground = true,
            Name = "EmailShare.SingleInstance"
        };
        thread.Start();
    }

    public void Dispose()
    {
        _cts.Cancel();
        if (_ownsMutex)
        {
            try
            {
                _mutex.ReleaseMutex();
            }
            catch (ApplicationException)
            {
            }
        }

        _settingsEvent?.Dispose();
        _mutex.Dispose();
        _cts.Dispose();
    }
}
