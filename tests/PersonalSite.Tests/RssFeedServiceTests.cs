using System.Xml.Linq;
using PersonalSite.Application.Services;
using Xunit;

namespace PersonalSite.Tests;

public class RssFeedServiceTests
{
    private readonly RssFeedService _sut = new();

    [Fact]
    public void Build_ProducesValidXml_WithEscapedPersianAndSpecialChars()
    {
        var item = new RssItem(
            "چرا صف پیام مهم است؟ <بخش اول>",
            "why-mq",
            "بررسی & تحلیل \"صف پیام\" در دات‌نت",
            new DateTime(2026, 8, 1, 10, 0, 0, DateTimeKind.Utc));

        var xml = _sut.Build([item], "Ali.dev", "https://example.com/");

        // Parses as XML (would throw if unescaped)
        var doc = XDocument.Parse(xml);
        var root = doc.Root;
        Assert.NotNull(root);
        Assert.Equal("rss", root!.Name.LocalName);
        Assert.Equal("2.0", root.Attribute("version")?.Value);

        var element = root.Descendants("item").Single();
        Assert.Equal("چرا صف پیام مهم است؟ <بخش اول>", element.Element("title")!.Value);
        Assert.Equal("https://example.com/blog/why-mq", element.Element("link")!.Value);
        Assert.Equal("Sat, 01 Aug 2026 10:00:00 GMT", element.Element("pubDate")!.Value);
    }

    [Fact]
    public void Build_TakesAtMost20Posts()
    {
        var items = Enumerable.Range(1, 30)
            .Select(i => new RssItem($"p{i}", $"p{i}", "s", DateTime.UtcNow));

        var xml = _sut.Build(items, "t", "https://example.com");
        var count = XDocument.Parse(xml).Descendants("item").Count();
        Assert.Equal(20, count);
    }
}
