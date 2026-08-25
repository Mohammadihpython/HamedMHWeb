using System.Xml.Linq;

namespace PersonalSite.Application.Services;

/// <summary>Builds a minimal but valid RSS 2.0 feed from published posts.</summary>
public class RssFeedService
{
    public string Build(IEnumerable<RssItem> items, string siteName, string baseUrl)
    {
        baseUrl = baseUrl.TrimEnd('/');

        var channel = new XElement("channel",
            new XElement("title", siteName),
            new XElement("link", baseUrl),
            new XElement("description", $"آخرین نوشته‌های {siteName}"),
            new XElement("language", "fa"),
            items.Take(20).Select(i =>
            {
                var url = $"{baseUrl}/blog/{i.Slug}";
                return new XElement("item",
                    new XElement("title", i.Title),
                    new XElement("link", url),
                    new XElement("guid", url),
                    new XElement("pubDate", i.PublishedAtUtc.ToUniversalTime().ToString("r")),
                    new XElement("description", i.Summary));
            }));

        var doc = new XDocument(new XDeclaration("1.0", "utf-8", null),
            new XElement("rss", new XAttribute("version", "2.0"), channel));

        return doc.Declaration + Environment.NewLine + doc;
    }
}

public record RssItem(string Title, string Slug, string Summary, DateTime PublishedAtUtc);
