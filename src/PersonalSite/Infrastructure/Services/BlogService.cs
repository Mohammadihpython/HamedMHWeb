using Markdig;
using Microsoft.EntityFrameworkCore;
using System.Text;
using System.Text.RegularExpressions;
using PersonalSite.Application;
using PersonalSite.Application.Services;
using PersonalSite.Domain;
using PersonalSite.Infrastructure.Data;

namespace PersonalSite.Infrastructure.Services;

public class BlogService(SiteDbContext db, IMarkdownService markdown, IOnceStore once, IWebHostEnvironment env) : IBlogService
{
    public async Task<List<BlogPostListItem>> GetPublishedAsync(
        string? tag = null, string? category = null, string? search = null,
        CancellationToken ct = default)
    {
        var query = db.BlogPosts.AsNoTracking().Where(p => p.IsPublished);

        if (!string.IsNullOrWhiteSpace(tag))
            query = query.Where(p => p.Tags.Contains(tag));

        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(p => p.Category != null && p.Category.Slug == category);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            var norm = TextHelpers.NormalizeSearch(term);
            // Fallback LIKE keeps the query index-friendly; normalisation is
            // applied in memory below (FTS5 not assumed present on all hosts).
            query = query.Where(p =>
                EF.Functions.Like(p.Title, $"%{term}%") ||
                EF.Functions.Like(p.Summary, $"%{term}%") ||
                EF.Functions.Like(p.ContentMarkdown, $"%{term}%"));
            var pre = await query.OrderByDescending(p => p.PublishedAt).ToListAsync(ct);
            return pre.Where(p => norm.Length == 0
                    || TextHelpers.NormalizeSearch(p.Title).Contains(norm)
                    || TextHelpers.NormalizeSearch(p.Summary).Contains(norm)
                    || TextHelpers.NormalizeSearch(p.ContentMarkdown).Contains(norm)
                    || TextHelpers.NormalizeSearch(term).Contains(TextHelpers.NormalizeSearch(p.Title)))
                .Select(p => new BlogPostListItem(
                    p.Id, TextHelpers.CleanTitle(p.Title), p.Slug,
                    TextHelpers.ToPlainText(p.Summary, 220), p.ReadTimeMinutes, p.PublishedAt,
                    p.CreatedAt, p.UpdatedAt, p.IsFeatured, p.Tags,
                    p.CategoryId, p.Category?.Name, p.Category?.Slug, p.Category?.AccentColor, p.Category?.IconName,
                    p.ViewCount, p.LikeCount, p.Comments.Count, p.CoverImageUrl))
                .ToList();
        }

        return await query
            .OrderByDescending(p => p.PublishedAt)
            .Select(p => new BlogPostListItem(
                p.Id, p.Title, p.Slug, p.Summary, p.ReadTimeMinutes, p.PublishedAt,
                p.CreatedAt, p.UpdatedAt, p.IsFeatured, p.Tags,
                p.CategoryId,
                p.Category != null ? p.Category.Name : null,
                p.Category != null ? p.Category.Slug : null,
                p.Category != null ? p.Category.AccentColor : null,
                p.Category != null ? p.Category.IconName : null,
                p.ViewCount, p.LikeCount, p.Comments.Count, p.CoverImageUrl))
            .ToListAsync(ct);
    }

    public async Task<List<string>> GetTagsAsync(CancellationToken ct = default)
    {
        var posts = await db.BlogPosts.AsNoTracking()
            .Where(p => p.IsPublished)
            .Select(p => p.Tags)
            .ToListAsync(ct);
        return posts.SelectMany(t => t).Distinct().OrderBy(t => t).ToList();
    }

    public async Task<List<BlogCategory>> GetCategoriesAsync(CancellationToken ct = default)
    {
        // Only categories that have at least one published post — keeps the chip row clean.
        return await db.BlogCategories.AsNoTracking()
            .Where(c => c.Posts.Any(p => p.IsPublished))
            .OrderBy(c => c.Order).ThenBy(c => c.Name)
            .ToListAsync(ct);
    }

    public Task<BlogPost?> GetPublishedBySlugAsync(string slug, CancellationToken ct = default) =>
        db.BlogPosts
            .Include(p => p.Comments)
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Slug == slug && p.IsPublished, ct);

    public async Task<BlogPostDetail?> GetDetailBySlugAsync(string slug, CancellationToken ct = default)
    {
        var post = await GetPublishedBySlugAsync(slug, ct);
        if (post is null) return null;

        return new BlogPostDetail(
            post.Id, post.Title, post.Slug, post.Summary, post.ContentHtml,
            post.ReadTimeMinutes, post.PublishedAt, post.CreatedAt, post.UpdatedAt, post.IsFeatured, post.Tags,
            post.CategoryId,
            post.Category?.Name,
            post.Category?.Slug,
            post.Category?.AccentColor,
            post.Category?.IconName,
            post.TableOfContents,
            post.ViewCount,
            post.LikeCount,
            post.Comments
                .OrderBy(c => c.CreatedAt)
                .Select(c => new CommentItem(c.Id, c.AuthorName, c.Body, c.CreatedAt))
                .ToList());
    }

    public async Task<BlogPost?> GetNextPublishedPostAsync(BlogPost current, CancellationToken ct = default) =>
        await db.BlogPosts.AsNoTracking()
            .Where(p => p.IsPublished && p.PublishedAt > current.PublishedAt && p.Id != current.Id)
            .OrderBy(p => p.PublishedAt)
            .FirstOrDefaultAsync(ct);

    public async Task IncrementViewCountAsync(int id, string ipHash, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(ipHash)) return;

        // Dedup: only count one view per IP per post (all-time) so the unique
        // visitor count per post is accurate. The in-memory store keeps this
        // fast; the PostVisit table is the persistent source of truth.
        var key = $"postview:{id}";
        var isNew = await once.AddOnceAsync(key, ipHash);
        if (!isNew) return;

        db.PostVisits.Add(new PostVisit
        {
            BlogPostId = id,
            IpHash = ipHash,
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync(ct);

        // Update the cached ViewCount to match the persistent unique count.
        await db.BlogPosts.Where(p => p.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.ViewCount, p => p.ViewCount + 1), ct);
    }

    public async Task<bool> LikeAsync(string slug, string visitorIdHash, CancellationToken ct = default)
    {
        var updated = await db.BlogPosts
            .Where(p => p.Slug == slug && p.IsPublished)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.LikeCount, p => p.LikeCount + 1), ct);
        return updated > 0;
    }

    public async Task<(bool Found, int Likes, int Dislikes, bool? YourVote)> VoteAsync(
        string slug, string visitorIdHash, bool isLike, CancellationToken ct = default)
    {
        var post = await db.BlogPosts.FirstOrDefaultAsync(p => p.Slug == slug && p.IsPublished, ct);
        if (post is null) return (false, 0, 0, null);

        var existing = await db.PostVotes
            .FirstOrDefaultAsync(v => v.BlogPostId == post.Id && v.VisitorIdHash == visitorIdHash, ct);

        var outcome = VoteDecision.Apply(existing?.IsLike, isLike);

        switch (outcome.YourVote)
        {
            case null when existing is not null:
                db.PostVotes.Remove(existing);
                break;
            case null:
                break; // no vote before and nothing to store
            case var vote when existing is null:
                db.PostVotes.Add(new PostVote
                {
                    BlogPostId = post.Id,
                    VisitorIdHash = visitorIdHash,
                    IsLike = vote.Value,
                    CreatedAtUtc = DateTime.UtcNow
                });
                break;
            case var vote:
                existing.IsLike = vote.Value;
                existing.CreatedAtUtc = DateTime.UtcNow;
                break;
        }

        post.LikeCount = Math.Max(0, post.LikeCount + outcome.LikeDelta);
        post.DislikeCount = Math.Max(0, post.DislikeCount + outcome.DislikeDelta);
        await db.SaveChangesAsync(ct);

        return (true, post.LikeCount, post.DislikeCount, outcome.YourVote);
    }

    public async Task<bool?> GetVisitorVoteAsync(string slug, string visitorIdHash, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(visitorIdHash)) return null;

        return await db.PostVotes.AsNoTracking()
            .Where(v => v.BlogPost.Slug == slug && v.VisitorIdHash == visitorIdHash)
            .Select(v => (bool?)v.IsLike)
            .FirstOrDefaultAsync(ct);
    }

    public Task<List<BlogPost>> GetAllForAdminAsync(CancellationToken ct = default) =>
        db.BlogPosts.AsNoTracking()
            .Include(p => p.Comments)
            .Include(p => p.Category)
            .OrderByDescending(p => p.PublishedAt)
            .ToListAsync(ct);

    public Task<BlogPost?> GetByIdAsync(int id, CancellationToken ct = default) =>
        db.BlogPosts.Include(p => p.Category).FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<BlogPost> SaveAsync(BlogPost post, CancellationToken ct = default)
    {
        // Server-side content pipeline: render once at save time.
        post.Title = TextHelpers.CleanTitle(post.Title);
        post.Slug = SlugGenerator.EnsureSlug(post.Slug, post.Title);
        var isHtmlPost = !string.IsNullOrWhiteSpace(post.HtmlFilePath);
        post.Summary = string.IsNullOrWhiteSpace(post.Summary)
            ? BuildSummary(isHtmlPost ? string.Empty : post.ContentMarkdown)
            : post.Summary;
        if (isHtmlPost)
        {
            // Body lives in the uploaded file; keep markdown columns inert.
            post.ContentHtml = string.Empty;
            post.TableOfContents = [];
            post.ReadTimeMinutes = Math.Max(1, (post.ContentMarkdown?.Length ?? 0) / 800);
        }
        else
        {
            post.ContentHtml = markdown.RenderToHtml(post.ContentMarkdown);
            post.TableOfContents = markdown.ExtractTableOfContents(post.ContentHtml);
            post.ReadTimeMinutes = markdown.CalculateReadTimeMinutes(post.ContentMarkdown);
        }

        if (post.Id == 0)
        {
            if (post.IsPublished && post.PublishedAt == default)
                post.PublishedAt = DateTime.UtcNow;
            post.CreatedAt = DateTime.UtcNow;
            post.UpdatedAt = DateTime.UtcNow;
            db.BlogPosts.Add(post);
        }
        else
        {
            var existing = await db.BlogPosts.Include(p => p.Comments).FirstAsync(p => p.Id == post.Id, ct);
            existing.Title = post.Title;
            existing.Slug = post.Slug;
            existing.Summary = post.Summary;
            existing.ContentMarkdown = post.ContentMarkdown;
            existing.HtmlFilePath = post.HtmlFilePath;
            existing.HtmlFileName = post.HtmlFileName;
            existing.CoverImageUrl = post.CoverImageUrl;
            existing.Tags = post.Tags;
            existing.CategoryId = post.CategoryId;
            existing.IsFeatured = post.IsFeatured;
            existing.ContentHtml = post.ContentHtml;
            existing.TableOfContents = post.TableOfContents;
            existing.ReadTimeMinutes = post.ReadTimeMinutes;

            // Publishing transition stamps PublishedAt.
            if (!existing.IsPublished && post.IsPublished)
                existing.PublishedAt = existing.PublishedAt == default ? DateTime.UtcNow : existing.PublishedAt;
            existing.IsPublished = post.IsPublished;
            existing.UpdatedAt = DateTime.UtcNow;

            await db.SaveChangesAsync(ct);
            return existing;
        }

        await db.SaveChangesAsync(ct);
        return post;
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var uploaded = await db.BlogPosts.AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new { p.HtmlFilePath, p.CoverImageUrl })
            .FirstOrDefaultAsync(ct);
        if (uploaded is not null)
        {
            DeleteHtmlFile(uploaded.HtmlFilePath);
            if (uploaded.CoverImageUrl?.StartsWith("/uploads/posts/", StringComparison.Ordinal) == true)
                DeleteHtmlFile(uploaded.CoverImageUrl);
        }
        await db.BlogPosts.Where(p => p.Id == id).ExecuteDeleteAsync(ct);
    }

    /// <summary>Deletes an uploaded post HTML file from App_Data/uploads/posts (traversal-safe).</summary>
    private void DeleteHtmlFile(string? htmlFilePath)
    {
        if (string.IsNullOrWhiteSpace(htmlFilePath)) return;
        var fileName = Path.GetFileName(htmlFilePath);
        if (string.IsNullOrEmpty(fileName)) return;
        var fullPath = Path.Combine(env.ContentRootPath, "App_Data", "uploads", "posts", fileName);
        try { if (File.Exists(fullPath)) File.Delete(fullPath); } catch { /* best effort */ }
    }

    public async Task SetPublishedAsync(int id, bool published, CancellationToken ct = default)
    {
        var post = await db.BlogPosts.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (post is null) return;

        if (published && !post.IsPublished && post.PublishedAt == default)
            post.PublishedAt = DateTime.UtcNow;
        post.IsPublished = published;
        await db.SaveChangesAsync(ct);
    }

    public async Task<List<BlogCategory>> GetAllBlogCategoriesAsync(CancellationToken ct = default) =>
        await db.BlogCategories.AsNoTracking()
            .OrderBy(c => c.Order).ThenBy(c => c.Name)
            .ToListAsync(ct);

    public async Task<BlogCategory> SaveBlogCategoryAsync(BlogCategory category, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(category.Slug))
            category.Slug = Slugify(category.Name);

        if (category.Id == 0)
            db.BlogCategories.Add(category);
        else
            db.BlogCategories.Update(category);

        await db.SaveChangesAsync(ct);
        return category;
    }

    public async Task DeleteBlogCategoryAsync(int id, CancellationToken ct = default) =>
        await db.BlogCategories.Where(c => c.Id == id).ExecuteDeleteAsync(ct);

    private static string Slugify(string text)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var ch in (text ?? string.Empty).Trim().ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(ch)) sb.Append(ch);
            else if (ch is ' ' or '-' or '_') sb.Append('-');
        }
        return System.Text.RegularExpressions.Regex.Replace(sb.ToString(), "-{2,}", "-").Trim('-');
    }

    private static string BuildSummary(string markdown)
    {
        var plain = Markdig.Markdown.ToPlainText(markdown ?? string.Empty,
            new MarkdownPipelineBuilder().UseAdvancedExtensions().Build());
        plain = plain.Trim();
        return plain.Length <= 200 ? plain : plain[..197].TrimEnd() + "…";
    }
}

public static class SlugGenerator
{
    public static string EnsureSlug(string? slug, string title)
    {
        if (!string.IsNullOrWhiteSpace(slug)) return Normalize(slug);

        var normalized = title.Normalize(NormalizationForm.FormKC);
        var sb = new System.Text.StringBuilder();
        foreach (var ch in normalized.ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(ch)) sb.Append(ch);
            else if (ch is ' ' or '-' or '_') sb.Append('-');
        }

        var result = Regex.Replace(sb.ToString(), "-{2,}", "-").Trim('-');
        return string.IsNullOrEmpty(result) ? $"post-{DateTime.UtcNow:yyyyMMddHHmmss}" : result;
    }

    private static string Normalize(string slug) =>
        Regex.Replace(slug.Trim().ToLowerInvariant(), @"\s+", "-");
}
