using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace EmailShare.Services;

public static partial class TitleCleanup
{
    private static readonly Regex MorePages = MorePagesPattern();

    public static bool IsEdgeWindowTitle(string? windowTitle)
    {
        if (string.IsNullOrWhiteSpace(windowTitle))
            return false;

        // Edge inserts a zero-width space in "Microsoft Edge" so a page cannot spoof the suffix.
        return StripFormatCharacters(windowTitle)
            .Contains("Microsoft Edge", StringComparison.OrdinalIgnoreCase);
    }

    public static string? CleanEdgeTitle(string? windowTitle)
    {
        if (string.IsNullOrWhiteSpace(windowTitle))
            return null;

        var title = StripFormatCharacters(windowTitle).Trim();
        const string suffix = " - Microsoft Edge";
        var index = title.LastIndexOf(suffix, StringComparison.OrdinalIgnoreCase);
        if (index >= 0)
            title = title[..index];

        title = MorePages.Replace(title, "");
        title = title.Trim();
        return title.Length == 0 ? null : title;
    }

    private static string StripFormatCharacters(string text)
    {
        StringBuilder? builder = null;
        for (var i = 0; i < text.Length; i++)
        {
            if (char.GetUnicodeCategory(text[i]) != UnicodeCategory.Format)
            {
                builder?.Append(text[i]);
                continue;
            }

            builder ??= new StringBuilder(text.Length).Append(text, 0, i);
        }

        return builder is null ? text : builder.ToString();
    }

    [GeneratedRegex(@" and \d+ more pages$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex MorePagesPattern();
}
