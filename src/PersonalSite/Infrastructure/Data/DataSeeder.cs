using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PersonalSite.Application.Services;
using PersonalSite.Domain;
using PersonalSite.Infrastructure.BackgroundServices;

namespace PersonalSite.Infrastructure.Data;

/// <summary>
/// One-shot startup seeder: migrations, admin account (from configuration),
/// sample content and a realistic 30-day visit history for the dashboard.
/// </summary>
public class DataSeeder(IServiceScopeFactory scopeFactory, IConfiguration config)
{
    public async Task SeedAsync()
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SiteDbContext>();

        // If migrations fail (stale DB from old schema), delete and recreate fresh.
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
        if (!await db.BlogPosts.AnyAsync())
            await SeedContentAsync(db);
        
        if (!await db.AboutMe.AnyAsync())
            await SeedAboutMeAsync(db);

        if (!await db.SiteSettings.AnyAsync())
            await SeedSiteSettingsAsync(db);

        var counters = scope.ServiceProvider.GetRequiredService<StatsCounters>();
        if (!await db.SiteVisits.AnyAsync())
            await SeedVisitsAsync(db, counters);
        else
            counters.SetToday(await db.SiteVisits.CountAsync(v => v.CreatedAt >= DateTime.UtcNow.Date));
    }

    private async Task SeedAdminAsync(IServiceProvider services)
    {
        var userManager = services.GetRequiredService<UserManager<IdentityUser>>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

        const string role = "Admin";
        if (!await roleManager.RoleExistsAsync(role))
            await roleManager.CreateAsync(new IdentityRole(role));

        var email = config["Admin:Email"] ?? "admin@local.dev";
        var password = config["Admin:Password"] ?? "ChangeMe!123";

        if (await userManager.FindByEmailAsync(email) is not null) return;

        var user = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
        var result = await userManager.CreateAsync(user, password);
        if (result.Succeeded)
            await userManager.AddToRoleAsync(user, role);
    }

    private static async Task SeedContentAsync(SiteDbContext db)
    {
        var markdown = new MarkdownService();

        // ----- Blog categories (taxonomy) -----
        var categories = new List<BlogCategory>
        {
            new()
            {
                Name = "معماری", Slug = "architecture", Order = 0,
                Description = "تصمیم‌های بزرگ، الگوهای توزیع‌شده و طراحی سیستم.",
                AccentColor = "#7c3aed", IconName = "blueprint"
            },
            new()
            {
                Name = "دات‌نت", Slug = "dotnet", Order = 1,
                Description = "C#، ASP.NET Core، EF Core و اکوسیستم مایکروسافت.",
                AccentColor = "#2563eb", IconName = "code"
            },
            new()
            {
                Name = "دیتابیس", Slug = "database", Order = 2,
                Description = "کوئری، ایندکس، مایگریشن و بهینه‌سازی.",
                AccentColor = "#0d9488", IconName = "database"
            },
            new()
            {
                Name = "رابط کاربری", Slug = "frontend", Order = 3,
                Description = "CSS، Blazor، طراحی واکنش‌گرا و تجربه کاربری.",
                AccentColor = "#db2777", IconName = "palette"
            }
        };
        db.BlogCategories.AddRange(categories);
        await db.SaveChangesAsync();

        // Helper: lookup by slug so the post seed stays readable.
        var catBySlug = categories.ToDictionary(c => c.Slug);

        var posts = new List<BlogPost>
        {
            new()
            {
                Title = "چرا صف پیام باید قلب سیستم توزیع‌شده‌ی شما باشه",
                Slug = "why-message-queue",
                Summary = "بررسی معماری صف پیام، تفاوت پردازش همزمان و غیرهمزمان و کاربرد صف در سیستم‌های پرترافیک با مثال واقعی.",
                ContentMarkdown = """
                    وقتی تعداد درخواست‌ها بالا می‌ره، پردازش همزمان دیگه جواب نمی‌ده. اینجاست که یک صف پیام درست، فرق بین یک سیستم پایدار و یک سیستم شکننده رو مشخص می‌کنه.

                    ## چرا صف؟
                    در معماری‌های مونولیتیک، دریافت درخواست و پردازش اون در یک مسیر اتفاق میفته. یعنی اگه پردازش سنگین باشه، کاربر باید منتظر بمونه.

                    ### جداسازی دریافت از پردازش
                    با صف پیام، وب‌سرور فقط درخواست رو می‌گیره و بلافاصله جواب می‌ده. پردازش واقعی در پس‌زمینه انجام می‌شه.

                    > نکته کلیدی: جدا کردن پردازش از دریافت درخواست، مقیاس‌پذیری واقعی رو ممکن می‌کنه.

                    ## پیاده‌سازی با RabbitMQ
                    در دات‌نت کتابخانه `RabbitMQ.Client` این کار رو ساده می‌کنه:

                    ```csharp
                    var factory = new ConnectionFactory { HostName = "localhost" };
                    using var connection = factory.CreateConnection();
                    ```

                    ### Retry و Dead-Letter
                    هر پردازشی ممکنه شکست بخوره. صف اصلی باید یک exchange برای retry داشته باشه و بعد از چند تلاش ناموفق، پیام به dead-letter queue بره تا بعداً بررسی بشه.

                    ## نتیجه‌گیری
                    صف پیام فقط یک ابزار نیست؛ یک تغییر طرز فکره. سیستم‌هایی که امروز بدون مشکل اسکیل می‌شن، تقریباً همیشه جایی در معماری‌شون صف دارن.
                    """,
                Tags = ["معماری", "دات‌نت"],
                CategoryId = catBySlug["architecture"].Id,
                IsPublished = true,
                IsFeatured = true,
                PublishedAt = DateTime.UtcNow.AddDays(-3),
                ViewCount = 842,
                LikeCount = 241
            },
            new()
            {
                Title = "بهینه‌سازی کوئری‌های EF Core",
                Slug = "ef-core-query-optimization",
                Summary = "از AsNoTracking و projection گرفته تا split query؛ تکنیک‌هایی که کوئری‌های کند رو دهها برابر سریع می‌کنن.",
                ContentMarkdown = """
                    کوئری کند معمولاً اولین نشونه‌ی مشکل نیست، آخرین نشونه‌ست. قبل از اینکه به دیتابیس سر زنیم، بیایید ببینیم EF Core چه امکاناتی برای بهینه‌سازی داره.

                    ## AsNoTracking
                    اگه فقط می‌خونید و آپدیت نمی‌کنید، حتماً از `AsNoTracking` استفاده کنید:

                    ```csharp
                    var posts = await db.Posts
                        .AsNoTracking()
                        .Where(p => p.IsPublished)
                        .ToListAsync();
                    ```

                    ## Projection به‌جای Entity کامل
                    کل ستون‌ها رو نخونید. فقط چیزی که UI لازم داره:

                    ### Split Query
                    برای include های چندتایی، `AsSplitQuery` از cartesian explosion جلوگیری می‌کنه.

                    > اندازه‌گیری قبل از بهینه‌سازی؛ حدس زدن دشمن performance است.

                    ## نتیجه
                    ترکیب این سه تکنیک معمولاً همون کافیه. اگه باز هم کند بود، مشکل احتمالاً ایندکس‌هاست نه ORM.
                    """,
                Tags = ["دیتابیس", "EF Core"],
                CategoryId = catBySlug["database"].Id,
                IsPublished = true,
                PublishedAt = DateTime.UtcNow.AddDays(-10),
                ViewCount = 517,
                LikeCount = 96
            },
            new()
            {
                Title = "راه‌اندازی Rate Limiting در ASP.NET Core",
                Slug = "rate-limiting-aspnetcore",
                Summary = "محدودیت نرخ درخواست با ابزارهای داخلی دات‌نت؛ محافظت از فرم تماس و API عمومی بدون هیچ پکیج خارجی.",
                ContentMarkdown = """
                    اسپم فرم تماس یکی از اون مشکلاتیه که تا خودتون تجربه نکنید جدی نمی‌گیرید. خوشبختانه دات‌نت ابزار داخلی برای این کار داره.

                    ## Fixed Window ساده
                    ```csharp
                    builder.Services.AddRateLimiter(options =>
                    {
                        options.AddFixedWindowLimiter("contact", o =>
                        {
                            o.Window = TimeSpan.FromMinutes(5);
                            o.PermitLimit = 1;
                        });
                    });
                    ```

                    ## Partition بر اساس IP
                    هر کاربر باید سهمیه‌ی خودش رو داشته باشه، نه سهمیه‌ی کل سایت رو.

                    ### شفافیت برای کاربر
                    پیام «لطفاً ۵ دقیقه دیگر تلاش کنید» خیلی بهتر از یک خطای خام ۴۲۹ هست.

                    > امنیت خوب، امنیتیه که کاربر متوجه سختی‌اش نمی‌شه.

                    ## جمع‌بندی
                    سه خط کد، صدها درخواست اسپم رو دفع می‌کنه.
                    """,
                Tags = ["دات‌نت", "امنیت"],
                CategoryId = catBySlug["dotnet"].Id,
                IsPublished = true,
                PublishedAt = DateTime.UtcNow.AddDays(-21),
                ViewCount = 389,
                LikeCount = 74
            },
            new()
            {
                Title = "آنلاین‌شمار زنده با SignalR و Redis",
                Slug = "live-online-counter-signalr",
                Summary = "معماری سبک شمارش کاربران آنلاین با heartbeat و Redis؛ بدون نگه‌داشتن session در دیتابیس.",
                ContentMarkdown = """
                    نمایش «۱۴ نفر آنلاین» در داشبورد، ساده به نظر می‌رسه ولی پیاده‌سازی درستش چند نکته ظریف داره.

                    ## تعریف آنلاین
                    آنلاین یعنی در ۵ دقیقه اخیر یک سیگنال زندگی فرستاده. همین.

                    ## Heartbeat
                    کلاینت هر ۳۰ ثانیه یک درخواست سبک می‌فرسته و TTL تمدید می‌شه. بستن مرورگر؟ بعد از ۵ دقیقه خودکار حذف می‌شه.

                    > سادگی، معتبرترین الگوی مهندسی است.

                    ## نتیجه
                    با چند خط کد و بدون session دیتابیسی، عدد آنلاین‌ها همیشه دقیق می‌مونه.
                    """,
                Tags = ["معماری", "SignalR"],
                CategoryId = catBySlug["architecture"].Id,
                IsPublished = false,
                PublishedAt = default,
                ViewCount = 0,
                LikeCount = 0
            }
        };

        foreach (var post in posts)
        {
            post.ContentHtml = markdown.RenderToHtml(post.ContentMarkdown);
            post.TableOfContents = markdown.ExtractTableOfContents(post.ContentHtml);
            post.ReadTimeMinutes = markdown.CalculateReadTimeMinutes(post.ContentMarkdown);
        }

        db.BlogPosts.AddRange(posts);

        db.Projects.AddRange(
            new Project
            {
                Title = "RealTime Queue Engine", Slug = "realtime-queue-engine",
                Description = "صف پیام سبک با پشتیبانی از retry و dead-letter",
                TechStack = [".NET 10", "Redis"], Category = "backend", IconName = "server",
                RepoUrl = "https://github.com/example/rtqe", Status = ProjectStatus.Active, Order = 0
            },
            new Project
            {
                Title = "Auth Gateway", Slug = "auth-gateway",
                Description = "سرویس احراز هویت مرکزی با JWT و Refresh Token",
                TechStack = ["ASP.NET", "PostgreSQL"], Category = "backend", IconName = "shield",
                Status = ProjectStatus.Archived, Order = 1
            },
            new Project
            {
                Title = "Live Analytics API", Slug = "live-analytics-api",
                Description = "جمع‌آوری و نمایش آمار بازدید به‌صورت لحظه‌ای",
                TechStack = ["SignalR", "EF Core"], Category = "opensource", IconName = "chart",
                RepoUrl = "https://github.com/example/live-analytics", DemoUrl = "/stats",
                Status = ProjectStatus.Active, Order = 2
            },
            new Project
            {
                Title = "Markdown Pipeline", Slug = "markdown-pipeline",
                Description = "کتابخانه کوچک برای رندر Markdown و استخراج فهرست مطالب سمت سرور",
                TechStack = [".NET", "Markdig"], Category = "opensource", IconName = "code",
                RepoUrl = "https://github.com/example/markdown-pipeline",
                Status = ProjectStatus.Active, Order = 3
            });

        db.ContactMessages.AddRange(
            new ContactMessage
            {
                Name = "سارا محمدی", Email = "sara@example.com",
                Message = "سلام، پروژه Auth Gateway رو دیدم. برای همکاری روی یک پروژه مشابه تمایل دارم صحبت کنیم.",
                CreatedAt = DateTime.UtcNow.AddDays(-6), IsRead = true
            },
            new ContactMessage
            {
                Name = "رضا کریمی", Email = "reza@example.com",
                Message = "مقاله صف پیام عالی بود. سوالی درباره dead-letter queue دارم؛ میشه ایمیل تبادل کرد؟",
                CreatedAt = DateTime.UtcNow.AddHours(-20), IsRead = false
            },
            new ContactMessage
            {
                Name = "شرکت داده‌پرداز", Email = "jobs@dadepardaz.example",
                Message = "برای موقعیت بک‌اند سینیور مایل به گفتگو درباره رزومه شما هستیم.",
                CreatedAt = DateTime.UtcNow.AddHours(-3), IsRead = false
            });

        await db.SaveChangesAsync();
    }

    private static async Task SeedVisitsAsync(SiteDbContext db, StatsCounters counters)
    {
        // Deterministic pseudo-random history so the demo dashboard looks alive.
        var random = new Random(42);
        var visits = new List<SiteVisit>();
        var now = DateTime.UtcNow;

        for (var dayOffset = 29; dayOffset >= 0; dayOffset--)
        {
            var baseDate = now.Date.AddDays(-dayOffset);
            var count = dayOffset == 0 ? random.Next(30, 60) : random.Next(60, 220);
            var visitorsToday = Math.Max(1, count / random.Next(3, 6));

            for (var i = 0; i < count; i++)
            {
                var createdAt = baseDate.AddHours(random.Next(8, 24)).AddMinutes(random.Next(0, 59));
                if (createdAt > now) createdAt = now.AddMinutes(-random.Next(1, 50));
                visits.Add(new SiteVisit
                {
                    Path = random.Next(4) switch
                    {
                        0 => "/",
                        1 => "/blog",
                        2 => $"/blog/{postsPaths[random.Next(postsPaths.Length)]}",
                        _ => "/projects"
                    },
                    IpHash = $"seed{random.Next(1000):000}",
                    VisitorIdHash = $"seedvisitor{random.Next(1, visitorsToday + 1)}",
                    UserAgent = "seed",
                    CreatedAt = createdAt
                });
            }
        }

        db.SiteVisits.AddRange(visits);
        await db.SaveChangesAsync();
        counters.SetToday(visits.Count(v => v.CreatedAt >= now.Date));
    }

    private static readonly string[] postsPaths = ["why-message-queue", "ef-core-query-optimization", "rate-limiting-aspnetcore"];

    private static async Task SeedAboutMeAsync(SiteDbContext db)
    {
        db.AboutMe.Add(new Domain.AboutMe
        {
            Id = 1,
            Bio = "طراحی سیستم‌های مقیاس‌پذیر با دات‌نت. اینجا پروژه‌هام، نوشته‌هام و آمار این وبسایت رو می‌بینی.",
            Skills = ["C#", "ASP.NET Core", "EF Core", "PostgreSQL", "SQLite", "Redis", "RabbitMQ", "Docker", "SignalR", "Clean Architecture"],
            WorkExperiences =
            [
                new Domain.WorkExperience { Period = "۱۴۰۲ - اکنون", Title = "بک‌اند سینیور", Description = "طراحی و پیاده‌سازی میکروسرویس‌ها با دات‌نت، صف پیام و دیتابیس‌های رابطه‌ای.", Company = "شرکت فناوری" },
                new Domain.WorkExperience { Period = "۱۴۰۰ - ۱۴۰۲", Title = "بک‌اند دولوپر", Description = "توسعه APIهای پرترافیک، بهینه‌سازی کوئری و مهاجرت به معماری تمیز.", Company = "شرکت نرم‌افزاری" },
                new Domain.WorkExperience { Period = "۱۳۹۸ - ۱۴۰۰", Title = "برنامه‌نویس", Description = "شروع مسیر حرفه‌ای با C# و وب؛ اولین پروژه‌های واقعی و یادگیری عمیق دات‌نت." }
            ],
            Education = ["کارشناسی کامپیوتر - دانشگاه تهران"],
            UpdatedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
    }

    private static async Task SeedSiteSettingsAsync(SiteDbContext db)
    {
        db.SiteSettings.Add(new Domain.SiteSettings
        {
            Id = 1,
            GitHubUrl = "https://github.com",
            LinkedInUrl = "https://linkedin.com",
            UpdatedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
    }
}
