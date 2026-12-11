namespace PersonalSite.Domain;

public class BlogPost
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    /// <summary>URL-friendly unique identifier.</summary>
    public string Slug { get; set; } = string.Empty;

    public string Summary { get; set; } = string.Empty;

    /// <summary>Raw markdown as written by the author.</summary>
    public string ContentMarkdown { get; set; } = string.Empty;

    /// <summary>Server-rendered HTML, produced when the post is saved.</summary>
    public string ContentHtml { get; set; } = string.Empty;

    /// <summary>
    /// When set, the post body is the uploaded HTML file served from this path
    /// (e.g. /uploads/posts/&lt;guid&gt;.html) instead of Markdown.
    /// </summary>
    public string? HtmlFilePath { get; set; }

    /// <summary>Original uploaded file name, shown in admin lists.</summary>
    public string? HtmlFileName { get; set; }

    public string? CoverImageUrl { get; set; }

    public int ReadTimeMinutes { get; set; }
    

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public DateTime PublishedAt { get; set; }

    public bool IsPublished { get; set; }

    public bool IsFeatured { get; set; }

    public List<string> Tags { get; set; } = [];

    public int? CategoryId { get; set; }
    public BlogCategory? Category { get; set; } = null!;

    public List<TocEntry> TableOfContents { get; set; } = [];

    public int ViewCount { get; set; }

    public int LikeCount { get; set; }

    public int DislikeCount { get; set; }

    public List<Comment> Comments { get; set; } = [];

    public List<PostVote> Votes { get; set; } = [];
}

/// <summary>One visitor's vote on a post. A visitor has at most one vote per post.</summary>
public class PostVote
{
    public long Id { get; set; }
    public int BlogPostId { get; set; }
    public BlogPost BlogPost { get; set; } = null!;

    /// <summary>SHA-256 of the anonymous visitor id — never a raw identity.</summary>
    public string VisitorIdHash { get; set; } = string.Empty;

    /// <summary>true = like, false = dislike.</summary>
    public bool IsLike { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public class TocEntry
{
    public string Id { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public int Level { get; set; }
}

public class Comment
{
    public int Id { get; set; }
    public int BlogPostId { get; set; }
    public BlogPost BlogPost { get; set; } = null!;

    public string AuthorName { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// One record per post view, keyed by IP hash. Used to compute all-time
/// unique-visitor counts per post. Old rows are pruned by the visit
/// ingestion cleanup pass.
/// </summary>
public class PostVisit
{
    public long Id { get; set; }
    public int BlogPostId { get; set; }
    public BlogPost BlogPost { get; set; } = null!;

    /// <summary>SHA-256 of (ip + salt). Raw IPs are never stored.</summary>
    public string IpHash { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
