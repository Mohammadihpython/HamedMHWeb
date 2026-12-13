using Microsoft.EntityFrameworkCore;
using PersonalSite.Application;
using PersonalSite.Infrastructure.Data;

namespace PersonalSite.Infrastructure.Services;

/// <summary>
/// Holds the palette chosen in the admin panel so every request can read it
/// without a database call. The database stays the source of truth.
/// </summary>
public class ThemeStore(IServiceProvider services)
{
    private volatile string _current = ThemeCatalog.Default;

    public string Current => _current;

    public ThemePalette Palette => ThemeCatalog.Get(_current);

    /// <summary>Reads the saved palette once at startup (after migrations and seeding).</summary>
    public void Initialize()
    {
        try
        {
            using var scope = services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<SiteDbContext>();
            var saved = db.SiteSettings.AsNoTracking().Select(s => s.Theme).FirstOrDefault();
            if (ThemeCatalog.IsValid(saved)) _current = saved!;
        }
        catch
        {
            _current = ThemeCatalog.Default;
        }
    }

    public void Set(string? id)
    {
        if (ThemeCatalog.IsValid(id)) _current = id!;
    }
}
