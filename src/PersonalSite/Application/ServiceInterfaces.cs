using PersonalSite.Application;
using PersonalSite.Domain;

namespace PersonalSite.Application;

public interface IMarkdownService
{
    string RenderToHtml(string markdown);

    /// <summary>Extracts h2/h3 headings (with Markdig auto ids) from rendered HTML.</summary>
    List<TocEntry> ExtractTableOfContents(string renderedHtml);

    int CalculateReadTimeMinutes(string markdown);
}

public interface IBlogService
{
    Task<List<BlogPostListItem>> GetPublishedAsync(string? tag = null, string? search = null, CancellationToken ct = default);
    Task<List<string>> GetTagsAsync(CancellationToken ct = default);
    Task<BlogPost?> GetPublishedBySlugAsync(string slug, CancellationToken ct = default);
    Task<BlogPostDetail?> GetDetailBySlugAsync(string slug, CancellationToken ct = default);
    Task<BlogPost?> GetNextPublishedPostAsync(BlogPost current, CancellationToken ct = default);
    Task IncrementViewCountAsync(int id, CancellationToken ct = default);
    Task<bool> LikeAsync(string slug, string visitorIdHash, CancellationToken ct = default);

    /// <summary>
    /// Records/switches/removes the visitor's like or dislike.
    /// Returns the fresh totals and the visitor's resulting vote
    /// (null means their vote was removed).
    /// </summary>
    Task<(bool Found, int Likes, int Dislikes, bool? YourVote)> VoteAsync(
        string slug, string visitorIdHash, bool isLike, CancellationToken ct = default);

    /// <summary>The visitor's current vote on a post: true=like, false=dislike, null=none.</summary>
    Task<bool?> GetVisitorVoteAsync(string slug, string visitorIdHash, CancellationToken ct = default);

    // admin
    Task<List<BlogPost>> GetAllForAdminAsync(CancellationToken ct = default);
    Task<BlogPost?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<BlogPost> SaveAsync(BlogPost post, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
    Task SetPublishedAsync(int id, bool published, CancellationToken ct = default);
}

public interface IProjectService
{
    Task<List<ProjectItem>> GetVisibleAsync(string? category = null, bool includeArchived = true, CancellationToken ct = default);
    Task<List<string>> GetCategoriesAsync(CancellationToken ct = default);

    // admin
    Task<List<Project>> GetAllForAdminAsync(CancellationToken ct = default);
    Task<Project> SaveAsync(Project project, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}

public interface IContactService
{
    Task<ContactResult> SubmitAsync(string name, string email, string message, CancellationToken ct = default);
    Task<int> GetUnreadCountAsync(CancellationToken ct = default);
    Task<List<ContactMessage>> GetAllAsync(CancellationToken ct = default);
    Task SetReadAsync(int id, bool isRead, CancellationToken ct = default);
}
