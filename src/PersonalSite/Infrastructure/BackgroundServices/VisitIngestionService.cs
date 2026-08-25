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
        var buffer = new List<SiteVisit>(BatchSize);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // Block for the first visit, then drain whatever else is already queued.
                var first = await queue.Reader.ReadAsync(stoppingToken);
                buffer.Add(first);
                while (buffer.Count < BatchSize && queue.Reader.TryRead(out var extra))
                    buffer.Add(extra);

                await using var scope = scopeFactory.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<SiteDbContext>();
                db.SiteVisits.AddRange(buffer);
                await db.SaveChangesAsync(stoppingToken);
                counters.AddTodayVisits(buffer.Count);
                logger.LogDebug("Flushed {Count} visits", buffer.Count);
                buffer.Clear();

                // Trim old raw visits (keep 120 days) so the file stays small.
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
/// Rolls over automatically at midnight UTC.
/// </summary>
public class StatsCounters
{
    private int _todayVisits;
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

    public void AddTodayVisits(int count)
    {
        lock (_lock)
        {
            RollIfNewDay();
            _todayVisits += count;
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

    private void RollIfNewDay()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (today != _today)
        {
            _today = today;
            _todayVisits = 0;
        }
    }
}
