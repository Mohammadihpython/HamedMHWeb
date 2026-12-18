using PersonalSite.Domain;

namespace PersonalSite.Application;

public record PublicStatsDto(
    int OnlineNow,
    int TodayVisits,
    int MonthMessages,
    double AvgApiMilliseconds,
    int TotalVisits,
    int UniqueVisitors,
    int MessagesTotal,
    int ProjectsCount,
    double UptimePercent,
    DateTime GeneratedAtUtc);

public record DailyVisitPoint(DateOnly Date, int Visits);

public record TopPostPoint(string Title, string Slug, int Views);

public record BlogPostListItem(
    int Id,
    string Title,
    string Slug,
    string Summary,
    int ReadTimeMinutes,
    DateTime PublishedAt,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    bool IsFeatured,
    List<string> Tags,
    int? CategoryId,
    string? CategoryName,
    string? CategorySlug,
    string? CategoryAccent,
    string? CategoryIcon,
    int ViewCount,
    int LikeCount,
    int CommentCount,
    string? CoverImageUrl = null);

public record BlogPostDetail(
    int Id,
    string Title,
    string Slug,
    string Summary,
    string ContentHtml,
    int ReadTimeMinutes,
    DateTime PublishedAt,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    bool IsFeatured,
    List<string> Tags,
    int? CategoryId,
    string? CategoryName,
    string? CategorySlug,
    string? CategoryAccent,
    string? CategoryIcon,
    List<TocEntry> Toc,
    int ViewCount,
    int LikeCount,
    List<CommentItem> Comments);

public record CommentItem(int Id, string AuthorName, string Body, DateTime CreatedAt);

public record ProjectItem(
    int Id,
    string Title,
    string Slug,
    string Description,
    List<string> TechStack,
    string Category,
    string IconName,
    string? RepoUrl,
    string? DemoUrl,
    string Status,
    bool IsFeatured = false,
    List<DiagramNode>? Diagram = null,
    string? Problem = null,
    string? Solution = null,
    List<DecisionRow>? Decisions = null,
    string? Result = null,
    string? RelatedPostSlug = null);

public record DecisionRow(string Decision, string Reason);

public record ContactResult(bool Success, string Message, int RetryAfterSeconds = 0);

public record ServerStatusItem(string Name, string Description, bool Healthy, string Details);
