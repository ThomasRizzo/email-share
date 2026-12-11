using System.Globalization;
using EmailShare.Models;

namespace EmailShare.Services;

public static class EmailComposer
{
    public static GmailMessage Compose(
        string toAddress,
        string recipientName,
        string senderDisplayName,
        EdgePage page,
        byte[] screenshotPng,
        DateTimeOffset sentAt)
    {
        var title = TextLines.OneLine(page.PageTitle);
        var sender = TextLines.OneLine(senderDisplayName);
        if (sender.Length == 0)
            sender = "Someone";

        var subject = title.Length == 0 ? "Shared screen" : "Shared page: " + title;
        var sent = sentAt.ToLocalTime().ToString("f", CultureInfo.CurrentCulture);
        var body = string.IsNullOrWhiteSpace(page.Url)
            ? MissingAddressBody(sender, page.ForegroundWindowTitle, sent)
            : FoundAddressBody(sender, title, page.Url, sent);

        var name = TextLines.OneLine(recipientName);
        return new GmailMessage
        {
            ToAddress = toAddress.Trim(),
            ToName = name.Length == 0 ? toAddress.Trim() : name,
            Subject = subject,
            Body = body,
            AttachmentPng = screenshotPng,
            AttachmentName = "screen.png"
        };
    }

    public static GmailMessage TestMessage(string toAddress, string recipientName)
    {
        var name = TextLines.OneLine(recipientName);
        return new GmailMessage
        {
            ToAddress = toAddress.Trim(),
            ToName = name.Length == 0 ? toAddress.Trim() : name,
            Subject = "Email Share test",
            Body = "This is a test from Email Share. The Share button can send a picture of the screen and the Edge page address.\r\n"
        };
    }

    private static string FoundAddressBody(string sender, string title, string url, string sent)
    {
        var pageLine = title.Length == 0 ? "Untitled" : title;
        return $"{sender} asked to share this page.\r\n\r\n" +
               $"Page: {pageLine}\r\n" +
               $"Address: {url}\r\n\r\n" +
               $"Sent: {sent}\r\n";
    }

    private static string MissingAddressBody(string sender, string? foregroundTitle, string sent)
    {
        var window = TextLines.OneLine(foregroundTitle);
        if (window.Length == 0)
            window = "Unknown";

        return $"{sender} asked to share what was on the screen.\r\n\r\n" +
               "No Edge page address could be read.\r\n" +
               $"The window in front was: {window}\r\n\r\n" +
               $"Sent: {sent}\r\n";
    }
}
