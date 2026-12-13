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
    Task<List<BlogPostListItem>> GetPublishedAsync(string? tag = null, string? category = null, string? search = null, CancellationToken ct = default);
    Task<List<string>> GetTagsAsync(CancellationToken ct = default);
    Task<List<BlogCategory>> GetCategoriesAsync(CancellationToken ct = default);
    Task<BlogPost?> GetPublishedBySlugAsync(string slug, CancellationToken ct = default);
    Task<BlogPostDetail?> GetDetailBySlugAsync(string slug, CancellationToken ct = default);
    Task<BlogPost?> GetNextPublishedPostAsync(BlogPost current, CancellationToken ct = default);
    Task IncrementViewCountAsync(int id, string ipHash, CancellationToken ct = default);
    Task<bool> LikeAsync(string slug, string visitorIdHash, CancellationToken ct = default);

    Task<(bool Found, int Likes, int Dislikes, bool? YourVote)> VoteAsync(
        string slug, string visitorIdHash, bool isLike, CancellationToken ct = default);

    Task<bool?> GetVisitorVoteAsync(string slug, string visitorIdHash, CancellationToken ct = default);

    // admin
    Task<List<BlogPost>> GetAllForAdminAsync(CancellationToken ct = default);
    Task<BlogPost?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<BlogPost> SaveAsync(BlogPost post, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
    Task SetPublishedAsync(int id, bool published, CancellationToken ct = default);

    // admin: blog categories (taxonomy)
    Task<List<BlogCategory>> GetAllBlogCategoriesAsync(CancellationToken ct = default);
    Task<BlogCategory> SaveBlogCategoryAsync(BlogCategory category, CancellationToken ct = default);
    Task DeleteBlogCategoryAsync(int id, CancellationToken ct = default);
}

public interface IProjectService
{
    Task<List<ProjectItem>> GetVisibleAsync(string? category = null, bool includeArchived = true, CancellationToken ct = default);
    Task<List<string>> GetCategoriesAsync(CancellationToken ct = default);
    Task<ProjectItem?> GetBySlugAsync(string slug, CancellationToken ct = default);

    // categories admin
    Task<List<ProjectCategory>> GetAllCategoriesAsync(CancellationToken ct = default);
    Task<ProjectCategory> SaveCategoryAsync(ProjectCategory category, CancellationToken ct = default);
    Task DeleteCategoryAsync(int id, CancellationToken ct = default);

    // admin
    Task<List<Project>> GetAllForAdminAsync(CancellationToken ct = default);
    Task<Project> SaveAsync(Project project, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}

public interface IContactService
{
    Task<ContactResult> SubmitAsync(string name, string email, string message, string? subject = null, CancellationToken ct = default);
    Task<int> GetUnreadCountAsync(CancellationToken ct = default);
    Task<List<ContactMessage>> GetAllAsync(CancellationToken ct = default);
    Task SetReadAsync(int id, bool isRead, CancellationToken ct = default);
}

public interface IAboutMeService
{
    Task<Domain.AboutMe?> GetAsync(CancellationToken ct = default);
    Task<Domain.AboutMe> SaveAsync(Domain.AboutMe aboutMe, CancellationToken ct = default);
}

public interface ISkillService
{
    /// <summary>Categories with their items, ordered exactly as saved.</summary>
    Task<List<Domain.SkillCategory>> GetAsync(bool visibleOnly = false, CancellationToken ct = default);

    /// <summary>Replaces the catalog with the given order; validates names and colors.</summary>
    Task SaveAsync(List<Domain.SkillCategory> categories, CancellationToken ct = default);
}

public interface ISiteSettingsService
{
    Task<Domain.SiteSettings> GetAsync(CancellationToken ct = default);
    Task<Domain.SiteSettings> SaveAsync(Domain.SiteSettings settings, CancellationToken ct = default);
}
