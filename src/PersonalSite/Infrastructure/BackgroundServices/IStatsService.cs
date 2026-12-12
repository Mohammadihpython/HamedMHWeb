using PersonalSite.Application;

namespace PersonalSite.Infrastructure.BackgroundServices;

/// <summary>Batches raw page visits and flushes them to the database periodically.</summary>
public interface IStatsService
{
    /// <summary>Cached public summary (safe to call on every request).</summary>
    Task<PublicStatsDto> GetPublicStatsAsync(CancellationToken ct = default);

    Task<List<DailyVisitPoint>> GetLast7DaysAsync(CancellationToken ct = default);
    Task<List<DailyVisitPoint>> GetLast30DaysAsync(CancellationToken ct = default);

    void RecordApiLatency(double milliseconds);

    double GetAverageApiLatency();

    int GetTodayVisitCount();
}
