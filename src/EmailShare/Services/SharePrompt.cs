using EmailShare.Models;

namespace EmailShare.Services;

public sealed record SharePrompt(string Heading, string Detail, string AddressLine, string Note)
{
    public const int DisplayLimit = 25;

    public static SharePrompt Build(string recipientName, EdgePage page)
    {
        var name = string.IsNullOrWhiteSpace(recipientName) ? "them" : recipientName.Trim();
        var heading = $"Send this to {name}?";
        if (!string.IsNullOrWhiteSpace(page.Url))
        {
            var title = string.IsNullOrWhiteSpace(page.PageTitle) ? "Untitled page" : page.PageTitle.Trim();
            return new SharePrompt(
                heading,
                Shorten(title),
                Shorten(page.Url.Trim()),
                "This sends a picture of the screen and the page address.");
        }

        var window = string.IsNullOrWhiteSpace(page.ForegroundWindowTitle)
            ? "Unknown"
            : page.ForegroundWindowTitle.Trim();
        return new SharePrompt(
            heading,
            "Couldn't read the page address. The email will still include the picture.",
            $"The window in front was: {Shorten(window)}",
            "This sends a picture of the screen.");
    }

    private static string Shorten(string text)
    {
        if (text.Length <= DisplayLimit)
            return text;

        return string.Concat(text.AsSpan(0, DisplayLimit - 3), "...");
    }
}
