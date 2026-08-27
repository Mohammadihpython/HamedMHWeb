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
        return aboutMe;
    }
}
