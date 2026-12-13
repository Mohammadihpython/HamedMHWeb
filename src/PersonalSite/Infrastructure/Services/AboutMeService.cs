using Microsoft.EntityFrameworkCore;
using PersonalSite.Application;
using PersonalSite.Domain;
using PersonalSite.Infrastructure.Data;

namespace PersonalSite.Infrastructure.Services;

public class AboutMeService(SiteDbContext db) : IAboutMeService
{
    public async Task<AboutMe?> GetAsync(CancellationToken ct = default)
    {
        return await db.AboutMe.AsNoTracking().FirstOrDefaultAsync(ct);
    }

    public async Task<AboutMe> SaveAsync(AboutMe aboutMe, CancellationToken ct = default)
    {
        aboutMe.UpdatedAtUtc = DateTime.UtcNow;

        // Every job needs a stable public id for /career/{key}. Keys are never
        // regenerated once assigned, so shared links keep working after edits.
        var usedKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var job in aboutMe.WorkExperiences)
        {
            if (string.IsNullOrWhiteSpace(job.Key) || !usedKeys.Add(job.Key))
            {
                do { job.Key = Guid.NewGuid().ToString("N")[..12]; }
                while (!usedKeys.Add(job.Key));
            }
        }

        var existing = await db.AboutMe.FirstOrDefaultAsync(ct);
        if (existing is null)
        {
            aboutMe.Id = 1;
            db.AboutMe.Add(aboutMe);
        }
        else
        {
            existing.Bio = aboutMe.Bio;
            existing.Skills = aboutMe.Skills;
            existing.WorkExperiences = aboutMe.WorkExperiences;
            existing.Education = aboutMe.Education;
            existing.ProfileImageUrl = aboutMe.ProfileImageUrl;
            existing.UpdatedAtUtc = aboutMe.UpdatedAtUtc;
        }

        await db.SaveChangesAsync(ct);
        return existing ?? aboutMe;
    }
}
