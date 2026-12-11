using System.Text.RegularExpressions;

namespace EmailShare.Services;

internal static partial class TextLines
{
    private static readonly Regex Whitespace = WhitespacePattern();

    public static string OneLine(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "";

        return Whitespace.Replace(value.Trim(), " ");
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespacePattern();
}
