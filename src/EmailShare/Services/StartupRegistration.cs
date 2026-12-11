using Microsoft.Win32;

namespace EmailShare.Services;

public static class StartupRegistration
{
    public const string ValueName = "EmailShare";

    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public static void Apply(bool enabled, string? exePath, IAppLog log)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
            if (key is null)
                return;

            if (!enabled)
            {
                key.DeleteValue(ValueName, throwOnMissingValue: false);
                return;
            }

            if (string.IsNullOrWhiteSpace(exePath))
                return;

            key.SetValue(ValueName, Quote(exePath));
        }
        catch (Exception ex)
        {
            log.Error("Could not update Windows startup", ex);
        }
    }

    public static string Quote(string exePath)
    {
        if (exePath.Length >= 2 && exePath.StartsWith('"') && exePath.EndsWith('"'))
            return exePath;

        return "\"" + exePath + "\"";
    }
}
