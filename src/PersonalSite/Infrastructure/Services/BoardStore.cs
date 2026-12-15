using System.Text.Json;
using PersonalSite.Domain;

namespace PersonalSite.Infrastructure.Services;

/// <summary>
/// The creative board cards. Stored as JSON in App_Data/board.json, which is
/// already backed up with the rest of App_Data, so the board needs no
/// database migration. Media files live in App_Data/uploads/board and are
/// served at /uploads/board; HTML cards are served sandboxed at /board/{Key}
/// like the career detail pages. A missing file simply means an empty board;
/// the seeder fills sensible starter cards from existing site data once.
/// </summary>
public sealed class BoardStore(IWebHostEnvironment env)
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private readonly object _lock = new();
    private List<BoardCard>? _cache;

    private string FilePath => Path.Combine(env.ContentRootPath, "App_Data", "board.json");
    /// <summary>True once the owner has saved the board at least once (seed-once marker).</summary>
    public bool HasSavedBoard => File.Exists(FilePath);
    public string MediaDir => Path.Combine(env.ContentRootPath, "App_Data", "uploads", "board");

    public async Task<List<BoardCard>> GetAsync(CancellationToken ct = default)
    {
        lock (_lock) { if (_cache is not null) return Clone(_cache); }
        await Gate.WaitAsync(ct);
        try
        {
            lock (_lock) { if (_cache is not null) return Clone(_cache); }
            var cards = await ReadFileAsync(ct);
            lock (_lock) _cache = cards;
            return Clone(cards);
        }
        finally { Gate.Release(); }
    }

    public IReadOnlyList<BoardCard> GetVisible()
    {
        lock (_lock) { return _cache is null ? [] : Clone(_cache).Where(c => c.IsVisible).ToList(); }
    }

    public async Task SaveAsync(List<BoardCard> cards, CancellationToken ct = default)
    {
        foreach (var card in cards)
        {
            card.Title = (card.Title ?? string.Empty).Trim();
            card.Body = (card.Body ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(card.Key))
                card.Key = Guid.NewGuid().ToString("N")[..12];
            if (card.Type is not ("text" or "image" or "video" or "drawing" or "html" or "link"))
                card.Type = "text";
            if (card.Color is not ("highlight" or "request" or "render" or "db"))
                card.Color = "highlight";
            if (card.Html is not null && card.Html.Length > 512 * 1024) card.Html = null;
            card.Width = card.Width < 40 || card.Width > 100 ? 0 : card.Width;
            card.Height = card.Height < 200 || card.Height > 900 ? 0 : card.Height;
        }

        await Gate.WaitAsync(ct);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            var tmp = FilePath + ".tmp";
            await File.WriteAllTextAsync(tmp, JsonSerializer.Serialize(cards, JsonOptions), ct);
            File.Move(tmp, FilePath, overwrite: true);
            lock (_lock) _cache = Clone(cards);
        }
        finally { Gate.Release(); }
    }

    private async Task<List<BoardCard>> ReadFileAsync(CancellationToken ct)
    {
        try
        {
            if (!File.Exists(FilePath)) return [];
            var json = await File.ReadAllTextAsync(FilePath, ct);
            if (string.IsNullOrWhiteSpace(json)) return [];
            return JsonSerializer.Deserialize<List<BoardCard>>(json) ?? [];
        }
        catch { return []; }
    }

    private static List<BoardCard> Clone(List<BoardCard> cards) => cards.Select(c => new BoardCard
    {
        Key = c.Key, Type = c.Type, Title = c.Title, Body = c.Body, Url = c.Url,
        Html = c.Html, Color = c.Color, IsVisible = c.IsVisible, IsWide = c.IsWide,
        Width = c.Width, Height = c.Height
    }).ToList();
}
