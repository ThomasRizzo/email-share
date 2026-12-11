using EmailShare.Services;

namespace EmailShare.Tests;

public class UrlAndTitleTests
{
    [Theory]
    [InlineData("  https://example.com/a  ", "https://example.com/a")]
    [InlineData("http://example.com", "http://example.com")]
    [InlineData("https://example.com/path?q=1", "https://example.com/path?q=1")]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData("\r\n", null)]
    [InlineData("javascript:alert(1)", null)]
    [InlineData("not a url", null)]
    [InlineData("example.com", null)]
    public void Normalize_keeps_http_urls_only(string raw, string? expected)
    {
        Assert.Equal(expected, UrlCleanup.Normalize(raw));
    }

    [Fact]
    public void Normalize_null_is_not_a_link()
    {
        Assert.Null(UrlCleanup.Normalize(null));
    }

    [Theory]
    [InlineData("Example Domain - Microsoft Edge", "Example Domain")]
    [InlineData("Example Domain and 3 more pages - Microsoft Edge", "Example Domain")]
    [InlineData("Example Domain - Personal - Microsoft Edge", "Example Domain - Personal")]
    [InlineData("Example Domain - Microsoft\u200B Edge", "Example Domain")]
    [InlineData("Example Domain and 3 more pages - Microsoft\u200B Edge", "Example Domain")]
    [InlineData("   ", null)]
    public void Clean_removes_the_browser_suffix(string raw, string? expected)
    {
        Assert.Equal(expected, TitleCleanup.CleanEdgeTitle(raw));
    }

    [Fact]
    public void Clean_null_title_is_null()
    {
        Assert.Null(TitleCleanup.CleanEdgeTitle(null));
    }

    [Theory]
    [InlineData("Example Domain - Personal - Microsoft\u200B Edge", true)]
    [InlineData("Example Domain - Microsoft Edge", true)]
    [InlineData("microsoft edge", true)]
    [InlineData("Notepad", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Edge_window_title_allows_the_zero_width_space(string? raw, bool expected)
    {
        Assert.Equal(expected, TitleCleanup.IsEdgeWindowTitle(raw));
    }
}
