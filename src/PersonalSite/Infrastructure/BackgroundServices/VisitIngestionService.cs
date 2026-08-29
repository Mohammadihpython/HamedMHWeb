using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using PersonalSite.Domain;
using PersonalSite.Infrastructure.Data;

namespace PersonalSite.Infrastructure.BackgroundServices;

/// <summary>
/// Drains the visit queue and flushes rows to SQLite in batches.
/// SQLite locks on write, so batching is what keeps page loads fast under traffic.
/// </summary>
public class VisitIngestionService(
    VisitQueue queue,
    IServiceScopeFactory scopeFactory,
    StatsCounters counters,
    ILogger<VisitIngestionService> logger) : BackgroundService
{
    private const int BatchSize = 500;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Seed today's unique IPs from DB so the counter survives restarts.
        try
        {
            await using var initScope = scopeFactory.CreateAsyncScope();
            var initDb = initScope.ServiceProvider.GetRequiredService<SiteDbContext>();
            var todayStart = DateTime.UtcNow.Date;
            var todayIps = await initDb.SiteVisits.AsNoTracking()
                .Where(v => v.CreatedAt >= todayStart && v.IpHash != "")
                .Select(v => v.IpHash)
                .Distinct()
                .ToListAsync(stoppingToken);
            counters.SeedTodayIps(todayIps);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to seed today's unique IPs from DB");
        }

        var buffer = new List<SiteVisit>(BatchSize);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var first = await queue.Reader.ReadAsync(stoppingToken);
                buffer.Add(first);
                while (buffer.Count < BatchSize && queue.Reader.TryRead(out var extra))
                    buffer.Add(extra);

                await using var scope = scopeFactory.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<SiteDbContext>();
                db.SiteVisits.AddRange(buffer);
                await db.SaveChangesAsync(stoppingToken);

                // Track unique IPs for the day.
                foreach (var v in buffer)
                    if (!string.IsNullOrEmpty(v.IpHash))
                        counters.AddUniqueIp(v.IpHash);

                counters.AddTodayVisits(buffer.Count);
                logger.LogDebug("Flushed {Count} visits", buffer.Count);
                buffer.Clear();

                var cutoff = DateTime.UtcNow.AddDays(-120);
                await db.SiteVisits.Where(v => v.CreatedAt < cutoff).ExecuteDeleteAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Visit ingestion batch failed; {Count} visits kept", buffer.Count);
                buffer.Clear();
                await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
            }
        }
    }
}

/// <summary>
/// Fast in-memory counters shared between request pipeline, ingestion and stats.
/// Tracks total visits AND unique IPs per day.
/// Rolls over automatically at midnight UTC.
/// </summary>
public class StatsCounters
{
    private int _todayVisits;
    private readonly HashSet<string> _todayIps = new();
    private DateOnly _today = DateOnly.FromDateTime(DateTime.UtcNow);
    private readonly object _lock = new();

    public int TodayVisits
    {
        get
        {
            lock (_lock)
            {
                RollIfNewDay();
                return _todayVisits;
            }
        }
    }

    public int TodayUniqueVisitors
    {
        get
        {
            lock (_lock)
            {
                RollIfNewDay();
                return _todayIps.Count;
            }
        }
    }

    public void AddTodayVisits(int count)
    {
        lock (_lock)
        {
            RollIfNewDay();
            _todayVisits += count;
        }
    }

    public void AddUniqueIp(string ipHash)
    {
        lock (_lock)
        {
            RollIfNewDay();
            _todayIps.Add(ipHash);
        }
    }

    public void SetToday(int value)
    {
        lock (_lock)
        {
            RollIfNewDay();
            _todayVisits = value;
        }
    }

    public void SeedTodayIps(IEnumerable<string> ipHashes)
    {
        lock (_lock)
        {
            RollIfNewDay();
            foreach (var ip in ipHashes)
                if (!string.IsNullOrEmpty(ip))
                    _todayIps.Add(ip);
        }
    }

    private void RollIfNewDay()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (today != _today)
        {
            _today = today;
            _todayVisits = 0;
            _todayIps.Clear();
        }
    }
}
