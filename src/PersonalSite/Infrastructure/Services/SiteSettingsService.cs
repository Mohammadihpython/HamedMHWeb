using Microsoft.EntityFrameworkCore;
using PersonalSite.Application;
using PersonalSite.Domain;
using PersonalSite.Infrastructure.Data;

namespace PersonalSite.Infrastructure.Services;

public class SiteSettingsService(SiteDbContext db) : ISiteSettingsService
{
    public async Task<SiteSettings> GetAsync(CancellationToken ct = default)
    {
        return await db.SiteSettings.AsNoTracking().FirstOrDefaultAsync(ct)
            ?? new SiteSettings { Id = 1 };
    }

    public async Task<SiteSettings> SaveAsync(SiteSettings settings, CancellationToken ct = default)
    {
        settings.UpdatedAtUtc = DateTime.UtcNow;

        var existing = await db.SiteSettings.FirstOrDefaultAsync(ct);
        if (existing is null)
        {
            settings.Id = 1;
            db.SiteSettings.Add(settings);
        }
        else
        {
            existing.GitHubUrl = settings.GitHubUrl;
            existing.LinkedInUrl = settings.LinkedInUrl;
            existing.TwitterUrl = settings.TwitterUrl;
            existing.TelegramUrl = settings.TelegramUrl;
            existing.InstagramUrl = settings.InstagramUrl;
            existing.ProfileImageUrl = settings.ProfileImageUrl;
            existing.Theme = string.IsNullOrWhiteSpace(settings.Theme) ? ThemeCatalog.Default : settings.Theme;
            existing.UpdatedAtUtc = settings.UpdatedAtUtc;
        }

        await db.SaveChangesAsync(ct);
        return settings;
    }
}
