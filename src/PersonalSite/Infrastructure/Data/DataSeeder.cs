using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PersonalSite.Application;
using PersonalSite.Domain;
using PersonalSite.Infrastructure.Data;

namespace PersonalSite.Infrastructure.Data;

public class DataSeeder(IServiceScopeFactory scopeFactory, IConfiguration config, ILogger<DataSeeder> logger)
{
    public async Task SeedAsync()
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SiteDbContext>();

        try
        {
            await db.Database.MigrateAsync();
        }
        catch
        {
            await db.Database.EnsureDeletedAsync();
            await db.Database.MigrateAsync();
        }

        await SeedAdminAsync(scope.ServiceProvider);
        await SeedSkillsAsync(db);
        await SeedBoardAsync(scope.ServiceProvider, db);
    }

    /// <summary>
    /// One-time starter cards for the creative board, built from data the site
    /// already has (latest job, skill layers, featured projects). Runs only
    /// while no board has ever been saved, so admin edits are never overwritten.
    /// </summary>
    private async Task SeedBoardAsync(IServiceProvider services, SiteDbContext db)
    {
        var board = services.GetRequiredService<PersonalSite.Infrastructure.Services.BoardStore>();
        if (board.HasSavedBoard) return;

        var cards = new List<BoardCard>();
        var colors = new[] { "highlight", "request", "render", "db" };

        var me = await db.AboutMe.AsNoTracking().FirstOrDefaultAsync();
        var latestJob = me?.WorkExperiences?.LastOrDefault();
        if (latestJob is not null && !string.IsNullOrWhiteSpace(latestJob.Title))
        {
            var body = string.Join("\n", new[] { latestJob.Period, latestJob.Company, latestJob.Description }
                .Where(x => !string.IsNullOrWhiteSpace(x)));
            cards.Add(new BoardCard
            {
                Type = "text", Title = latestJob.Title, Body = body,
                Color = "highlight", IsWide = true
            });
        }

        var categories = await db.SkillCategories.Include(c => c.Items).AsNoTracking()
            .OrderBy(c => c.SortOrder).ThenBy(c => c.Id).ToListAsync();
        var colorIndex = 0;
        foreach (var category in categories.Where(c => c.IsVisible))
        {
            var names = category.Items.OrderBy(i => i.SortOrder).Select(i => i.Name).ToList();
            if (names.Count == 0) continue;
            cards.Add(new BoardCard
            {
                Type = "text", Title = category.Name,
                Body = string.Join(" · ", names),
                Color = colors[colorIndex++ % colors.Length]
            });
        }

        var projects = await db.Projects.AsNoTracking()
            .OrderByDescending(p => p.IsFeatured).ThenBy(p => p.Order).Take(3).ToListAsync();
        foreach (var project in projects.Where(p => !string.IsNullOrWhiteSpace(p.Title) && !string.IsNullOrWhiteSpace(p.Slug)))
        {
            cards.Add(new BoardCard
            {
                Type = "link",
                Title = project.Title,
                Body = string.IsNullOrWhiteSpace(project.Description) ? project.Title : project.Description,
                Url = $"/projects/{project.Slug}",
                Color = colors[colorIndex++ % colors.Length]
            });
        }

        if (cards.Count > 0) await board.SaveAsync(cards);
    }

    /// <summary>
    /// One-time backfill: stable career keys for existing jobs, and the skill
    /// catalog from the legacy "name|kind" list. Runs only when a table is empty,
    /// so admin edits are never overwritten on restart.
    /// </summary>
    private async Task SeedSkillsAsync(SiteDbContext db)
    {
        var me = await db.AboutMe.FirstOrDefaultAsync();
        if (me is null) return;

        var keysChanged = false;
        foreach (var job in me.WorkExperiences.Where(j => string.IsNullOrWhiteSpace(j.Key)))
        {
            job.Key = Guid.NewGuid().ToString("N")[..12];
            keysChanged = true;
        }
        if (keysChanged) await db.SaveChangesAsync();

        if (await db.SkillCategories.AnyAsync() || me.Skills.Count == 0) return;

        var colors = new Dictionary<string, string>
        {
            ["ui"] = "#4A7350",
            ["web"] = "#0C3B2E",
            ["data"] = "#8A5F2E"
        };

        var categoryOrder = 0;
        foreach (var layer in me.Skills.Select(s => TextHelpers.LayerFor(s)).Distinct())
        {
            var category = new SkillCategory
            {
                Name = layer.Label,
                Color = colors.GetValueOrDefault(layer.Kind, "#0C3B2E"),
                SortOrder = categoryOrder++,
                IsVisible = true
            };

            var itemOrder = 0;
            foreach (var skill in me.Skills.Where(s => TextHelpers.LayerFor(s).Kind == layer.Kind))
                category.Items.Add(new SkillItem { Name = TextHelpers.SkillName(skill), SortOrder = itemOrder++ });

            db.SkillCategories.Add(category);
        }

        await db.SaveChangesAsync();
        logger.LogInformation("Seeded {Count} skill categories from the legacy skills list", categoryOrder);
    }

    private async Task SeedAdminAsync(IServiceProvider services)
    {
        var userManager = services.GetRequiredService<UserManager<IdentityUser>>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

        const string role = "Admin";
        if (!await roleManager.RoleExistsAsync(role))
            await roleManager.CreateAsync(new IdentityRole(role));

        var email = config["Admin:Email"] ?? "admin@local.dev";
        var configuredPassword = config["Admin:Password"];

        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            if (!await userManager.IsInRoleAsync(existing, role))
                await userManager.AddToRoleAsync(existing, role);

            // Single-admin site: keep the password in sync with appsettings so that
            // a redeploy with a new password always works. If the configured password
            // fails the policy, leave the existing password in place and warn.
            if (!string.IsNullOrEmpty(configuredPassword))
            {
                var token = await userManager.GeneratePasswordResetTokenAsync(existing);
                var reset = await userManager.ResetPasswordAsync(existing, token, configuredPassword);
                if (reset.Succeeded)
                {
                    logger.LogInformation("Reset password for admin '{Email}' from configuration", email);
                }
                else
                {
                    logger.LogWarning(
                        "Could not reset admin '{Email}' password from configuration: {Errors}",
                        email,
                        string.Join("; ", reset.Errors.Select(e => e.Description)));
                }
            }
            return;
        }

        var password = configuredPassword;
        var user = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
        var result = await userManager.CreateAsync(user, password);

        if (!result.Succeeded)
        {
            logger.LogWarning(
                "Configured Admin:Password failed the Identity policy ({Errors}). " +
                "Generating a strong random password for the seeded admin '{Email}'. " +
                "Set a real password via /admin or update appsettings and reset.",
                string.Join("; ", result.Errors.Select(e => e.Description)),
                email);

            password = GenerateStrongPassword();
            user = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
            result = await userManager.CreateAsync(user, password);
        }

        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(user, role);
            logger.LogInformation("Seeded admin user '{Email}'", email);
        }
        else
        {
            logger.LogError(
                "Failed to seed admin user '{Email}': {Errors}",
                email,
                string.Join("; ", result.Errors.Select(e => e.Description)));
        }
    }

    private static string GenerateStrongPassword()
    {
        const string upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
        const string lower = "abcdefghijkmnopqrstuvwxyz";
        const string digits = "23456789";
        const string symbols = "!@#$%^&*?_-";
        var all = upper + lower + digits + symbols;
        var bytes = new byte[16];
        System.Security.Cryptography.RandomNumberGenerator.Fill(bytes);
        var chars = new char[16];
        chars[0] = upper[bytes[0] % upper.Length];
        chars[1] = lower[bytes[1] % lower.Length];
        chars[2] = digits[bytes[2] % digits.Length];
        chars[3] = symbols[bytes[3] % symbols.Length];
        for (var i = 4; i < 16; i++)
            chars[i] = all[bytes[i] % all.Length];
        return new string(chars);
    }
}
