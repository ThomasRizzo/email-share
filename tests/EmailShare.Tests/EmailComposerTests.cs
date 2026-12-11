using System.Globalization;
using EmailShare.Models;
using EmailShare.Services;

namespace EmailShare.Tests;

public class EmailComposerTests
{
    private static readonly DateTimeOffset SentAt = new(2026, 12, 11, 15, 4, 0, TimeSpan.Zero);

    [Fact]
    public void Compose_includes_the_page_and_the_picture()
    {
        var png = new byte[] { 1, 2, 3, 4 };
        var page = new EdgePage("https://example.com", "Example Domain", "Example Domain - Microsoft Edge");

        var message = EmailComposer.Compose(
            "sam@gmail.com",
            "Sam",
            "Grandma",
            page,
            png,
            SentAt);

        var sent = SentAt.ToLocalTime().ToString("f", CultureInfo.CurrentCulture);
        Assert.Equal("Shared page: Example Domain", message.Subject);
        Assert.Contains("Grandma asked to share this page.", message.Body);
        Assert.Contains("Page: Example Domain", message.Body);
        Assert.Contains("Address: https://example.com", message.Body);
        Assert.Contains(sent, message.Body);
        Assert.Equal("screen.png", message.AttachmentName);
        Assert.Equal(png, message.AttachmentPng);
        Assert.DoesNotContain("app-password-value", message.Subject + message.Body);
        Assert.DoesNotContain("\n", message.Subject);
    }

    [Fact]
    public void Compose_says_when_the_address_is_missing()
    {
        var page = new EdgePage(null, null, "Notepad");

        var message = EmailComposer.Compose(
            "sam@gmail.com",
            "Sam",
            "Grandma",
            page,
            [9, 9],
            SentAt);

        Assert.Equal("Shared screen", message.Subject);
        Assert.Contains("No Edge page address could be read.", message.Body);
        Assert.Contains("The window in front was: Notepad", message.Body);
        Assert.Equal("screen.png", message.AttachmentName);
        Assert.DoesNotContain("app-password-value", message.Subject + message.Body);
    }

    [Fact]
    public void Compose_collapses_a_title_onto_one_line()
    {
        var page = new EdgePage("https://example.com", "Hello\r\nWorld", "Hello");

        var message = EmailComposer.Compose("sam@gmail.com", "Sam", "Grandma", page, [1], SentAt);

        Assert.Equal("Shared page: Hello World", message.Subject);
        Assert.Contains("Page: Hello World", message.Body);
    }

    [Fact]
    public void Test_message_has_no_picture()
    {
        var message = EmailComposer.TestMessage("sam@gmail.com", "Sam");

        Assert.Equal("Email Share test", message.Subject);
        Assert.Null(message.AttachmentPng);
        Assert.DoesNotContain("app-password-value", message.Body);
    }
}
