using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using PersonalSite.Infrastructure.Data;

namespace PersonalSite.Infrastructure;

public class DatabaseHealthCheck(SiteDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await db.Database.CanConnectAsync(cancellationToken)
                ? HealthCheckResult.Healthy("دیتابیس در دسترس است")
                : HealthCheckResult.Unhealthy("اتصال دیتابیس برقرار نیست");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("خطای دیتابیس", exception: ex);
        }
    }
}
