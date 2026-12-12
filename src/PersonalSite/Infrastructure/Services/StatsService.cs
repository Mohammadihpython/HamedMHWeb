using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PersonalSite.Application;
using PersonalSite.Infrastructure.BackgroundServices;

namespace PersonalSite.Infrastructure.Services;

/// <summary>
/// All public stats are plain SQLite queries behind a short memory cache —
/// dashboards never hit the raw visits table on every request.
/// Registered as a singleton; creates its own scopes for DbContext access.
/// </summary>
public class StatsService(
    IServiceScopeFactory scopeFactory,
    StatsCounters counters,
    IHealthSampler healthSampler,
    IMemoryCache cache,
    OnlineTracker onlineTracker) : IStatsService
{
    private readonly LatencyWindow _latencies = new();

    public async Task<PublicStatsDto> GetPublicStatsAsync(CancellationToken ct = default)
    {
        var dto = await cache.GetOrCreateAsync("public-stats", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30);
            return await ComputePublicStatsAsync(ct);
        });
        return dto;
    }

    private async Task<PublicStatsDto> ComputePublicStatsAsync(CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<Data.SiteDbContext>();

        var monthStart = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        return new PublicStatsDto(
            OnlineNow: onlineTracker.GetOnlineCount(),
            TodayVisits: counters.TodayUniqueVisitors,
            MonthMessages: await db.ContactMessages.AsNoTracking().CountAsync(m => m.CreatedAt >= monthStart, ct),
            AvgApiMilliseconds: Math.Round(_latencies.Average(), 1),
            TotalVisits: await db.SiteVisits.AsNoTracking().CountAsync(ct),
            UniqueVisitors: await db.SiteVisits.AsNoTracking()
                .Where(v => v.IpHash != "")
                .Select(v => v.IpHash).Distinct().CountAsync(ct),
            MessagesTotal: await db.ContactMessages.AsNoTracking().CountAsync(ct),
            ProjectsCount: await db.Projects.AsNoTracking().CountAsync(ct),
            UptimePercent: healthSampler.GetUptimePercent(),
            GeneratedAtUtc: DateTime.UtcNow);
    }

    public async Task<List<DailyVisitPoint>> GetLast7DaysAsync(CancellationToken ct = default)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<Data.SiteDbContext>();

        var cutoff = DateTime.UtcNow.Date.AddDays(-6);

        // Count unique IPs per day — each unique IpHash on a given calendar day = 1 visitor.
        var rows = await db.SiteVisits.AsNoTracking()
            .Where(v => v.CreatedAt >= cutoff && v.IpHash != "")
            .Select(v => new { v.CreatedAt, v.IpHash })
            .ToListAsync(ct);

        var result = new List<DailyVisitPoint>(7);
        for (var i = 6; i >= 0; i--)
        {
            var date = DateOnly.FromDateTime(DateTime.UtcNow.Date.AddDays(-i));
            var dayStart = date.ToDateTime(TimeOnly.MinValue);
            var dayEnd = dayStart.AddDays(1);
            var uniqueIps = rows
                .Where(r => r.CreatedAt >= dayStart && r.CreatedAt < dayEnd)
                .Select(r => r.IpHash)
                .Distinct()
                .Count();
            result.Add(new DailyVisitPoint(date, uniqueIps));
        }

        return result;
    }

    public async Task<List<DailyVisitPoint>> GetLast30DaysAsync(CancellationToken ct = default)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<Data.SiteDbContext>();
        var cutoff = DateTime.UtcNow.Date.AddDays(-29);
        var rows = await db.SiteVisits.AsNoTracking()
            .Where(v => v.CreatedAt >= cutoff && v.IpHash != "")
            .Select(v => new { v.CreatedAt, v.IpHash }).ToListAsync(ct);
        var result = new List<DailyVisitPoint>(30);
        for (var i = 29; i >= 0; i--)
        {
            var date = DateOnly.FromDateTime(DateTime.UtcNow.Date.AddDays(-i));
            var dayStart = date.ToDateTime(TimeOnly.MinValue);
            var dayEnd = dayStart.AddDays(1);
            result.Add(new DailyVisitPoint(date, rows.Where(r => r.CreatedAt >= dayStart && r.CreatedAt < dayEnd).Select(r => r.IpHash).Distinct().Count()));
        }
        return result;
    }

    public void RecordApiLatency(double milliseconds) => _latencies.Add(milliseconds);

    public double GetAverageApiLatency() => _latencies.Average();

    public int GetTodayVisitCount() => counters.TodayUniqueVisitors;
}

internal class LatencyWindow
{
    private readonly object _lock = new();
    private readonly Queue<double> _values = new();
    private const int Capacity = 300;

    public void Add(double value)
    {
        lock (_lock)
        {
            if (_values.Count == Capacity) _values.Dequeue();
            _values.Enqueue(value);
        }
    }

    public double Average()
    {
        lock (_lock)
        {
            return _values.Count == 0 ? 0 : _values.Average();
        }
    }
}
