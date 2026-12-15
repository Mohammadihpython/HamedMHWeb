namespace PersonalSite.Domain;

/// <summary>
/// One card on the creative board shown on the home page. The board is the
/// owner's personal showcase: work experience, skills, projects, tools, and
/// free-form cards he adds himself (note, image, video, drawing, HTML page,
/// or link). Cards are stored in App_Data/board.json (see BoardStore), so no
/// database change is needed. Html is a whole admin-authored HTML document,
/// served sandboxed at /board/{Key} exactly like career detail pages.
/// </summary>
public class BoardCard
{
    /// <summary>Stable public id for /board/{Key}; assigned on save, never reused.</summary>
    public string Key { get; set; } = string.Empty;
    /// <summary>text | image | video | drawing | html | link</summary>
    public string Type { get; set; } = "text";
    public string Title { get; set; } = string.Empty;
    /// <summary>Note text, caption, or link label/description.</summary>
    public string Body { get; set; } = string.Empty;
    /// <summary>Media file URL (/uploads/board/...), drawing URL, or link target.</summary>
    public string? Url { get; set; }
    /// <summary>Full HTML document for html cards (served at /board/{Key}).</summary>
    public string? Html { get; set; }
    /// <summary>Palette accent: highlight | request | render | db.</summary>
    public string Color { get; set; } = "highlight";
    public bool IsVisible { get; set; } = true;
    /// <summary>Wide cards span two grid columns on wide screens.</summary>
    public bool IsWide { get; set; }
    /// <summary>HTML cards only: frame width as a percent of the card column
    /// (40-100). 0 means the default 100. For wide cards the width is ignored.</summary>
    public int Width { get; set; }
    /// <summary>HTML cards only: frame height in pixels (200-900).
    /// 0 means the default 420.</summary>
    public int Height { get; set; }
}
