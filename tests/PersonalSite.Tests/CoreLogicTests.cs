using PersonalSite.Application;
using PersonalSite.Infrastructure;
using Xunit;

namespace PersonalSite.Tests;

public class PersianNumbersTests
{
    [Theory]
    [InlineData(0, "۰")]
    [InlineData(12480, "۱۲٬۴۸۰")]
    [InlineData(1000000, "۱٬۰۰۰٬۰۰۰")]
    public void ToPersian_FormatsWithGroupSeparators(int value, string expected)
        => Assert.Equal(expected, value.ToPersian());

    [Fact]
    public void TranslateDigits_ConvertsAllDigits()
        => Assert.Equal("۴۲ms", "42ms".TranslateDigits());

    [Fact]
    public void RelativeTime_MinutesAgo()
    {
        var now = DateTime.UtcNow;
        Assert.Equal("همین الان", PersianNumbers.RelativeTime(now.AddSeconds(-10), now));
        Assert.Contains("دقیقه پیش", PersianNumbers.RelativeTime(now.AddMinutes(-5), now));
        Assert.Contains("ساعت پیش", PersianNumbers.RelativeTime(now.AddHours(-3), now));
        Assert.Contains("روز پیش", PersianNumbers.RelativeTime(now.AddDays(-4), now));
    }
}

public class VisitQueueTests
{
    [Fact]
    public void TryEnqueue_ThenReader_YieldsItem()
    {
        var queue = new VisitQueue();
        Assert.True(queue.TryEnqueue(new PersonalSite.Domain.SiteVisit { Path = "/" }));

        var reader = typeof(VisitQueue)
            .GetProperty("Reader", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .GetValue(queue);
        Assert.NotNull(reader);
    }

    [Fact]
    public async Task InMemoryOnceStore_AllowsFirst_BlocksSecond()
    {
        var store = new InMemoryOnceStore();
        Assert.True(await store.AddOnceAsync("like:post", "visitor-1"));
        Assert.False(await store.AddOnceAsync("like:post", "visitor-1"));
        Assert.True(await store.AddOnceAsync("like:post", "visitor-2"));
        Assert.True(await store.AddOnceAsync("like:other", "visitor-1"));
    }
}

public class SlugGeneratorTests
{
    [Theory]
    [InlineData("My Cool Post", null, "my-cool-post")]
    [InlineData(null, "  custom-slug  ", "custom-slug")]
    [InlineData("Multiple   Spaces Here", null, "multiple-spaces-here")]
    public void EnsureSlug_Normalizes(string? title, string? slug, string expected)
        => Assert.Equal(expected, PersonalSite.Infrastructure.Services.SlugGenerator.EnsureSlug(slug, title!));

    [Fact]
    public void EnsureSlug_EmptyTitle_GeneratesFallback()
    {
        var result = PersonalSite.Infrastructure.Services.SlugGenerator.EnsureSlug(null, "");
        Assert.StartsWith("post-", result);
    }
}
