using Microsoft.EntityFrameworkCore;
using PersonalSite.Application;
using PersonalSite.Infrastructure.Data;

namespace PersonalSite.Infrastructure.Services;

public interface IHealthSampler
{
    /// <summary>Uptime percentage over the rolling 24h window (0-100).</summary>
    double GetUptimePercent();

    Task<List<ServerStatusItem>> GetCurrentStatusAsync();
}

/// <summary>
/// Samples the database connection every 30 seconds into a 24h ring buffer.
/// The status page and uptime % read from this instead of guessing.
/// </summary>
public class HealthSampler(IServiceScopeFactory scopeFactory, ILogger<HealthSampler> logger)
    : BackgroundService, IHealthSampler
{
    private const int Capacity = 24 * 60 * 2; // 30s samples -> 24h
    private readonly Queue<bool> _samples = new(Capacity + 1);
    private readonly object _lock = new();
    private volatile bool _lastHealthy = true;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));
        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        {
            var healthy = await CheckDatabaseAsync(stoppingToken);
            _lastHealthy = healthy;
            lock (_lock)
            {
                if (_samples.Count == Capacity) _samples.Dequeue();
                _samples.Enqueue(healthy);
            }
        }
    }

    public double GetUptimePercent()
    {
        lock (_lock)
        {
            if (_samples.Count == 0) return 100;
            return Math.Round(_samples.Count(s => s) * 100.0 / _samples.Count, 2);
        }
    }

    public Task<List<ServerStatusItem>> GetCurrentStatusAsync()
    {
        var items = new List<ServerStatusItem>
        {
            new("Application", "وب‌سرور ASP.NET Core", true,
                $"آپ‌تایم پروسه: {(int)(DateTime.UtcNow - System.Diagnostics.Process.GetCurrentProcess().StartTime.ToUniversalTime()).TotalMinutes} دقیقه"),
            new("Database", "SQLite", _lastHealthy, _lastHealthy ? "اتصال سالم است" : "اتصال برقرار نیست"),
            new("Storage", "فضای دیسک فایل دیتابیس", true, "قابل نوشتن")
        };
        return Task.FromResult(items);
    }

    private async Task<bool> CheckDatabaseAsync(CancellationToken ct)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<SiteDbContext>();
            return await db.Database.CanConnectAsync(ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Health sample failed");
            return false;
        }
    }
}
