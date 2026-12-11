using System.Text;
using EmailShare.Models;
using EmailShare.Services;

namespace EmailShare.Tests;

public class SettingsStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "email-share-tests", Guid.NewGuid().ToString("n"));

    private string SettingsPath => Path.Combine(_directory, "settings.json");

    [Fact]
    public void Round_trip_hides_the_password()
    {
        var store = new SettingsStore(SettingsPath, new FakeProtector());
        store.Save(Sample(), "secret-password");

        var json = File.ReadAllText(SettingsPath);
        Assert.DoesNotContain("secret-password", json);
        Assert.Contains("protected:", json, StringComparison.Ordinal);

        var (loaded, password) = store.Load();
        Assert.Equal("secret-password", password);
        Assert.Equal("elder@gmail.com", loaded.FromAddress);
        Assert.Equal("sam@gmail.com", loaded.ToAddress);
        Assert.Equal("Sam", loaded.RecipientName);
        Assert.Equal(ScreenCorner.TopLeft, loaded.Corner);
        Assert.Equal(@"\\.\DISPLAY1", loaded.MonitorDeviceName);
        Assert.False(loaded.StartWithWindows);
    }

    [Fact]
    public void Save_without_a_new_password_keeps_the_old_one()
    {
        var store = new SettingsStore(SettingsPath, new FakeProtector());
        store.Save(Sample(), "secret-password");
        var updated = Sample();
        updated.RecipientName = "Alex";

        store.Save(updated, null);

        var (loaded, password) = store.Load();
        Assert.Equal("secret-password", password);
        Assert.Equal("Alex", loaded.RecipientName);
    }

    [Fact]
    public void Spaces_in_the_app_password_are_removed()
    {
        var store = new SettingsStore(SettingsPath, new FakeProtector());
        store.Save(Sample(), "abcd efgh ijkl mnop");

        var json = File.ReadAllText(SettingsPath);
        Assert.DoesNotContain("abcd efgh ijkl mnop", json);
        Assert.DoesNotContain("abcdefghijklmnop", json);

        var (_, password) = store.Load();
        Assert.Equal("abcdefghijklmnop", password);
    }

    [Fact]
    public void Corrupt_file_loads_as_empty_settings()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(SettingsPath, "{ this is not json");
        var store = new SettingsStore(SettingsPath, new FakeProtector());

        var (loaded, password) = store.Load();

        Assert.Null(password);
        Assert.Equal("", loaded.FromAddress);
        Assert.Equal(ScreenCorner.BottomRight, loaded.Corner);
        Assert.True(loaded.StartWithWindows);
    }

    [Fact]
    public void Missing_file_loads_as_empty_settings()
    {
        var store = new SettingsStore(SettingsPath, new FakeProtector());

        var (loaded, password) = store.Load();

        Assert.Null(password);
        Assert.Equal("", loaded.ToAddress);
        Assert.True(loaded.StartWithWindows);
    }

    [Fact]
    public void Ready_requires_both_addresses_a_name_and_a_password()
    {
        var settings = Sample();
        Assert.True(SettingsStore.IsReady(settings, "abcdefghijklmnop"));
        Assert.False(SettingsStore.IsReady(settings, " "));
        Assert.False(SettingsStore.IsReady(settings, null));

        settings.FromAddress = "not-an-email";
        Assert.False(SettingsStore.IsReady(settings, "abcdefghijklmnop"));
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }

    private static AppSettings Sample() => new()
    {
        FromAddress = "elder@gmail.com",
        ToAddress = "sam@gmail.com",
        RecipientName = "Sam",
        Corner = ScreenCorner.TopLeft,
        MonitorDeviceName = @"\\.\DISPLAY1",
        StartWithWindows = false
    };

    private sealed class FakeProtector : ISecretProtector
    {
        public string Protect(string plainText) =>
            "protected:" + Convert.ToBase64String(Encoding.UTF8.GetBytes(plainText));

        public string? Unprotect(string? protectedText)
        {
            const string prefix = "protected:";
            if (protectedText is null || !protectedText.StartsWith(prefix, StringComparison.Ordinal))
                return null;

            return Encoding.UTF8.GetString(Convert.FromBase64String(protectedText[prefix.Length..]));
        }
    }
}
