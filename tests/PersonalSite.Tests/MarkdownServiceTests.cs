using PersonalSite.Application.Services;
using Xunit;

namespace PersonalSite.Tests;

public class MarkdownServiceTests
{
    private readonly MarkdownService _sut = new();

    [Fact]
    public void CalculateReadTime_ShortText_ReturnsAtLeastOneMinute()
    {
        var minutes = _sut.CalculateReadTimeMinutes("سلام! این یک متن کوتاه است.");
        Assert.Equal(1, minutes);
    }

    [Fact]
    public void CalculateReadTime_LongPersianText_ScalesWithWordCount()
    {
        // ~360 words -> ~2 minutes at 180 wpm
        var word = "برنامه‌نویسی ";
        var markdown = string.Concat(Enumerable.Repeat(word, 360));
        var minutes = _sut.CalculateReadTimeMinutes(markdown);
        Assert.True(minutes is >= 2 and <= 3, $"expected ~2 but got {minutes}");
    }

    [Fact]
    public void RenderToHtml_HeadingsGetStableIds()
    {
        var html = _sut.RenderToHtml("## مقدمه\n\n### چرا صف؟\n\nمتن");
        Assert.Contains("<h2", html);
        Assert.Contains("id=", html);
    }

    [Fact]
    public void ExtractTableOfContents_PicksUpH2AndH3_WithMatchingIds()
    {
        var html = _sut.RenderToHtml("## معماری سیستم\n\nمقدمه\n\n### لایه دیتابیس\n\nپایان");
        var toc = _sut.ExtractTableOfContents(html);

        Assert.Equal(2, toc.Count);
        Assert.All(toc, e => Assert.False(string.IsNullOrWhiteSpace(e.Id)));
        Assert.Equal("معماری سیستم", toc[0].Text);
        Assert.Equal(2, toc[0].Level);
        Assert.Equal(3, toc[1].Level);
    }

    [Fact]
    public void ExtractTableOfContents_EmptyHtml_ReturnsEmptyList()
    {
        Assert.Empty(_sut.ExtractTableOfContents(""));
    }

    [Fact]
    public void CountWords_CountsPersianAndLatin()
    {
        Assert.Equal(4, MarkdownService.CountWords("one دو three چهار"));
        Assert.Equal(0, MarkdownService.CountWords("   "));
    }
}
