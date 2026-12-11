using System.Text.Json;
using System.Text.Json.Serialization;
using EmailShare.Models;

namespace EmailShare.Services;

public interface ISecretProtector
{
    string Protect(string plainText);

    string? Unprotect(string? protectedText);
}

public sealed class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string _path;
    private readonly ISecretProtector _protector;
    private readonly IAppLog _log;

    public SettingsStore(string path, ISecretProtector protector, IAppLog? log = null)
    {
        _path = path;
        _protector = protector;
        _log = log ?? NullAppLog.Instance;
    }

    public static string DefaultDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EmailShare");

    public static string DefaultPath => Path.Combine(DefaultDirectory, "settings.json");

    public static bool IsReady(AppSettings settings, string? appPassword) =>
        EmailAddressRules.IsValid(settings.FromAddress)
        && EmailAddressRules.IsValid(settings.ToAddress)
        && !string.IsNullOrWhiteSpace(settings.RecipientName)
        && !string.IsNullOrWhiteSpace(appPassword);

    public static string StripPassword(string appPassword) =>
        new(appPassword.Where(character => !char.IsWhiteSpace(character)).ToArray());

    public (AppSettings Settings, string? AppPassword) Load()
    {
        StoredFile stored;
        try
        {
            if (!File.Exists(_path))
                return (new AppSettings(), null);

            var json = File.ReadAllText(_path);
            stored = JsonSerializer.Deserialize<StoredFile>(json, JsonOptions) ?? new StoredFile();
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            _log.Error("Could not read settings", ex);
            return (new AppSettings(), null);
        }

        var settings = new AppSettings
        {
            FromAddress = stored.FromAddress?.Trim() ?? "",
            ToAddress = stored.ToAddress?.Trim() ?? "",
            RecipientName = stored.RecipientName?.Trim() ?? "",
            Corner = stored.Corner,
            MonitorDeviceName = string.IsNullOrWhiteSpace(stored.MonitorDeviceName) ? null : stored.MonitorDeviceName,
            StartWithWindows = stored.StartWithWindows
        };

        var password = _protector.Unprotect(stored.ProtectedAppPassword);
        if (string.IsNullOrWhiteSpace(password))
            password = null;

        return (settings, password);
    }

    public void Save(AppSettings settings, string? appPassword)
    {
        var existingPassword = Load().AppPassword;
        var typed = string.IsNullOrWhiteSpace(appPassword) ? "" : StripPassword(appPassword);
        var passwordToStore = typed.Length == 0 ? existingPassword : typed;

        var stored = new StoredFile
        {
            FromAddress = settings.FromAddress.Trim(),
            ToAddress = settings.ToAddress.Trim(),
            RecipientName = settings.RecipientName.Trim(),
            Corner = settings.Corner,
            MonitorDeviceName = string.IsNullOrWhiteSpace(settings.MonitorDeviceName) ? null : settings.MonitorDeviceName,
            StartWithWindows = settings.StartWithWindows,
            ProtectedAppPassword = string.IsNullOrWhiteSpace(passwordToStore)
                ? null
                : _protector.Protect(passwordToStore)
        };

        var directory = Path.GetDirectoryName(_path);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        File.WriteAllText(_path, JsonSerializer.Serialize(stored, JsonOptions));
    }

    private sealed class StoredFile
    {
        public string? FromAddress { get; set; }

        public string? ToAddress { get; set; }

        public string? RecipientName { get; set; }

        public ScreenCorner Corner { get; set; } = ScreenCorner.BottomRight;

        public string? MonitorDeviceName { get; set; }

        public bool StartWithWindows { get; set; } = true;

        public string? ProtectedAppPassword { get; set; }
    }
}
