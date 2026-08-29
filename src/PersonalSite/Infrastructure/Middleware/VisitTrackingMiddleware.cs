using System.Diagnostics;
using PersonalSite.Infrastructure.BackgroundServices;
using PersonalSite.Infrastructure.Services;

namespace PersonalSite.Infrastructure.Middleware;

/// <summary>
/// Privacy-first tracking:
/// - assigns an anonymous visitor id cookie (no PII)
/// - hashes IP with a salt before anything touches storage
/// - records API latency for the public dashboard
/// - enqueues raw visits into the batch queue (never writes directly)
/// - deduplicates visits per IP per day (unique visitors per day)
/// </summary>
public class VisitTrackingMiddleware(RequestDelegate next, IConfiguration config, OnlineTracker onlineTracker)
{
    private static readonly HashSet<string> SkippedPrefixes =
    [
        "/_framework", "/_blazor", "/_vs", "/css", "/js", "/lib", "/favicon",
        "/health", "/api/", "/assets/", "/PersonalSite.styles.css"
    ];

    public async Task InvokeAsync(HttpContext context, VisitQueue queue, IStatsService stats, IOnceStore once)
    {
        var sw = Stopwatch.StartNew();

        var request = context.Request;
        var shouldTrack = ShouldTrack(request);
        string? visitorId = shouldTrack ? EnsureVisitorCookie(context) : null;

        try
        {
            await next(context);

            if (shouldTrack && context.Response.StatusCode is >= 200 and < 400)
            {
                var ipHash = HashIp(context.Connection.RemoteIpAddress?.ToString(), config);

                // Always track IP for real-time online count (independent of DB dedup).
                if (!string.IsNullOrEmpty(ipHash))
                    onlineTracker.Track(ipHash);

                var today = DateTime.UtcNow.ToString("yyyyMMdd");

                // Dedup: only record one visit per IP per day per path.
                if (!string.IsNullOrEmpty(ipHash))
                {
                    var key = $"visit:{today}:{request.Path}";
                    var isNew = await once.AddOnceAsync(key, ipHash);
                    if (!isNew)
                        return; // already counted this IP on this path today
                }

                queue.TryEnqueue(new Domain.SiteVisit
                {
                    Path = Truncate(request.Path.Value ?? "/", 300),
                    IpHash = ipHash,
                    UserAgent = Truncate(request.Headers.UserAgent.ToString(), 250),
                    VisitorIdHash = Hashing.Sha256(visitorId ?? ""),
                    CreatedAt = DateTime.UtcNow
                });
            }
        }
        finally
        {
            sw.Stop();
            stats.RecordApiLatency(sw.Elapsed.TotalMilliseconds);
        }
    }

    private static bool ShouldTrack(HttpRequest request)
    {
        if (!HttpMethods.IsGet(request.Method)) return false;
        if (request.Path.HasValue && SkippedPrefixes.Any(p => request.Path.StartsWithSegments(p))) return false;
        return !request.Path.Value!.Contains('.');
    }

    private static string EnsureVisitorCookie(HttpContext context)
    {
        const string cookieName = "ps_vid";
        if (context.Request.Cookies.TryGetValue(cookieName, out var existing) &&
            !string.IsNullOrWhiteSpace(existing))
            return existing;

        var id = Guid.NewGuid().ToString("N");
        context.Response.Cookies.Append(cookieName, id, new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            IsEssential = true,
            MaxAge = TimeSpan.FromDays(365)
        });
        return id;
    }

    internal static string HashIp(string? ip, IConfiguration config)
    {
        if (string.IsNullOrEmpty(ip)) return "";
        var salt = config["Privacy:IpSalt"] ?? "dev-salt-change-me";
        return Hashing.Sha256($"{salt}:{ip}");
    }

    private static string Truncate(string value, int max) =>
        value.Length <= max ? value : value[..max];
}
