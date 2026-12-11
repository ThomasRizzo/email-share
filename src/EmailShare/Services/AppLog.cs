namespace EmailShare.Services;

public interface IAppLog
{
    void Error(string message, Exception? exception = null, string? secret = null);
}

public sealed class FileAppLog : IAppLog
{
    private readonly string _path;

    public FileAppLog(string? path = null)
    {
        var directory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "EmailShare",
            "logs");
        _path = path ?? Path.Combine(directory, "email-share.log");
    }

    public void Error(string message, Exception? exception = null, string? secret = null)
    {
        try
        {
            var directory = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            var text = $"{DateTimeOffset.Now:u} {message}";
            if (exception is not null)
                text += $" {exception.GetType().Name}: {exception.Message}";
            if (!string.IsNullOrEmpty(secret))
                text = text.Replace(secret, "***", StringComparison.Ordinal);

            var info = new FileInfo(_path);
            if (info.Exists && info.Length > 200_000)
            {
                var previous = _path + ".old";
                File.Delete(previous);
                File.Move(_path, previous);
            }

            File.AppendAllText(_path, text + Environment.NewLine);
        }
        catch
        {
            // A logging failure must not stop the share button.
        }
    }
}

public sealed class NullAppLog : IAppLog
{
    public static readonly NullAppLog Instance = new();

    public void Error(string message, Exception? exception = null, string? secret = null)
    {
    }
}
