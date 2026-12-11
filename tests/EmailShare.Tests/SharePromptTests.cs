using EmailShare.Models;
using EmailShare.Services;

namespace EmailShare.Tests;

public class SharePromptTests
{
    [Fact]
    public void Build_shows_the_address_when_it_was_read()
    {
        var prompt = SharePrompt.Build("Sam", new EdgePage("https://example.com", "Example Domain", "Example Domain - Microsoft Edge"));

        Assert.Equal("Send this to Sam?", prompt.Heading);
        Assert.Equal("Example Domain", prompt.Detail);
        Assert.Equal("https://example.com", prompt.AddressLine);
        Assert.Contains("page address", prompt.Note);
    }

    [Fact]
    public void Build_says_when_the_address_is_missing()
    {
        var prompt = SharePrompt.Build("Sam", new EdgePage(null, null, "Notepad"));

        Assert.Contains("Couldn't read the page address", prompt.Detail);
        Assert.Contains("Notepad", prompt.AddressLine);
        Assert.Equal("This sends a picture of the screen.", prompt.Note);
    }

    [Fact]
    public void Build_limits_the_title_and_address_to_25_characters()
    {
        var title = new string('T', 40);
        var url = "https://example.com/" + new string('a', 30);
        var prompt = SharePrompt.Build("Sam", new EdgePage(url, title, "x"));

        Assert.Equal(new string('T', 22) + "...", prompt.Detail);
        Assert.Equal(25, prompt.Detail.Length);
        Assert.Equal("https://example.com/aa...", prompt.AddressLine);
        Assert.Equal(25, prompt.AddressLine.Length);
    }

    [Fact]
    public void Build_keeps_a_title_and_address_that_are_already_short()
    {
        var title = new string('T', 25);
        var prompt = SharePrompt.Build("Sam", new EdgePage("https://example.com", title, "x"));

        Assert.Equal(title, prompt.Detail);
        Assert.Equal("https://example.com", prompt.AddressLine);
    }

    [Fact]
    public void Build_limits_the_window_title_when_the_address_is_missing()
    {
        var prompt = SharePrompt.Build("Sam", new EdgePage(null, null, new string('W', 40)));

        Assert.Equal("The window in front was: " + new string('W', 22) + "...", prompt.AddressLine);
    }
}
