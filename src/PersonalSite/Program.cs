using System.Buffers;
using System.Security.Cryptography;
using System.Security.Claims;
using System.Security.Cryptography.X509Certificates;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.FileProviders;
using Microsoft.EntityFrameworkCore;
using PersonalSite.Application;
using PersonalSite.Application.Services;
using PersonalSite.Components;
using PersonalSite.Domain;
using PersonalSite.Infrastructure;
using PersonalSite.Infrastructure.BackgroundServices;
using PersonalSite.Infrastructure.Data;
using PersonalSite.Infrastructure.Middleware;
using PersonalSite.Infrastructure.Services;
using Serilog;

using PersonalSite.Components.Visualizations;

var builder = WebApplication.CreateBuilder(args);
//
//
// builder.WebHost.ConfigureKestrel((_, options) =>
// {
//     var certPath = Path.Combine(builder.Environment.ContentRootPath,"aspnetapp.pfx");
//     var certPassword = builder.Configuration["CertificatePassword"]; // Read from config/env vars
//
//     if (File.Exists(certPath) && !string.IsNullOrEmpty(certPassword))
//     {
//         options.ListenAnyIP(5211, listenOptions =>
//         {
//             listenOptions.UseHttps(new X509Certificate2(certPath, certPassword));
//         });
//     }
//     else
//     {
//         // Fallback to HTTP if certificate is not found, to avoid the crash
//         options.ListenAnyIP(80); 
//     }
// });
// ---------- Logging (Serilog: console + rolling file) ----------
builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File(Path.Combine("App_Data", "logs", "log-.txt"),
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 14));

var sqlitePath = Path.Combine(builder.Environment.ContentRootPath, "App_Data");
Directory.CreateDirectory(sqlitePath);

// ---------- Data ----------
builder.Services.AddSingleton<PersonalSite.Infrastructure.Services.RequestTraceStore>();
builder.Services.AddSingleton<PersonalSite.Infrastructure.Services.ResumeStore>();
builder.Services.AddSingleton<PersonalSite.Infrastructure.Services.BoardStore>();
builder.Services.AddSingleton<PersonalSite.Infrastructure.Services.TraceDbInterceptor>();
builder.Services.AddDbContext<SiteDbContext>((sp, options) =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Sqlite"))
        .AddInterceptors(sp.GetRequiredService<PersonalSite.Infrastructure.Services.TraceDbInterceptor>()));

// ---------- Identity (single-admin cookie auth) ----------
builder.Services
    .AddIdentityCore<IdentityUser>(options =>
    {
        options.Password.RequiredLength = 10;
        options.Password.RequireDigit = true;
        options.Password.RequireNonAlphanumeric = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        options.User.RequireUniqueEmail = true;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<SiteDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultScheme = IdentityConstants.ApplicationScheme;
        options.DefaultChallengeScheme = IdentityConstants.ApplicationScheme;
    })
    .AddCookie(IdentityConstants.ApplicationScheme, options =>
    {
        options.LoginPath = "/admin/login";
        options.AccessDeniedPath = "/admin/login";
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.SlidingExpiration = true;
    });
builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();

// ---------- App services ----------
builder.Services.AddMemoryCache();
builder.Services.AddHttpClient();
builder.Services.AddOutputCache();
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<UploadSessionStore>();
builder.Services.AddSingleton<PersonalSite.Infrastructure.Services.ThemeStore>();
builder.Services.AddSingleton<IMarkdownService, CreativeMarkdownService>();
    builder.Services.AddSingleton<VisualizationRegistry>();
    builder.Services.AddSingleton<IVisualizationAnimator, VisualizationAnimator>();
    builder.Services.AddSingleton<IBlogVisualizationRenderer, InteractiveTableRenderer>();
builder.Services.AddSingleton<RssFeedService>();
builder.Services.AddScoped<IBlogService, BlogService>();
builder.Services.AddScoped<IProjectService, ProjectService>();
builder.Services.AddScoped<IContactService, ContactService>();
    builder.Services.AddScoped<IAboutMeService, AboutMeService>();
    builder.Services.AddScoped<ISkillService, SkillService>();
    builder.Services.AddScoped<ISiteSettingsService, SiteSettingsService>();builder.Services.AddSingleton<IStatsService, StatsService>();
builder.Services.AddSingleton<OnlineTracker>();
builder.Services.AddSingleton<StatsCounters>();
builder.Services.AddSingleton<VisitQueue>();
builder.Services.AddSingleton<IVisitQueue>(sp => sp.GetRequiredService<VisitQueue>());
builder.Services.AddSingleton<IOnceStore, InMemoryOnceStore>();
builder.Services.AddSingleton<IHealthSampler, HealthSampler>();
builder.Services.AddHostedService<HealthSampler>(sp => (HealthSampler)sp.GetRequiredService<IHealthSampler>());
builder.Services.AddHostedService<VisitIngestionService>();

// ---------- Rate limiting (transparent, per-IP) ----------
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddPolicy("contact", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            PartitionKey(context),
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 1,
                Window = TimeSpan.FromMinutes(5),
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0
            }));

    options.AddPolicy("comments", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            PartitionKey(context),
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 3,
                Window = TimeSpan.FromMinutes(10)
            }));

    options.AddPolicy("trace", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            PartitionKey(context),
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 60, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));

    options.OnRejected = async (context, ct) =>
    {
        var http = context.HttpContext;
        // Friendly, transparent redirects instead of a raw 429.
        if (http.Request.Path == "/api/contact")
        {
            http.Response.Redirect("/contact?status=limit");
        }
        else
        {
            http.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            http.Response.ContentType = "text/plain; charset=utf-8";
            await http.Response.WriteAsync("درخواست‌های زیاد؛ لطفاً چند دقیقه دیگر دوباره تلاش کنید.", ct);
        }
    };

    static string PartitionKey(HttpContext context) =>
        context.Connection.RemoteIpAddress?.ToString() ?? "anonymous";
});

// ---------- Razor components ----------
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// ---------- Health ----------
builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database", tags: ["ready"]);

var app = builder.Build();

// ---------- Pipeline ----------
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseSerilogRequestLogging();
app.Use(async (context, next) =>
{
    var traceStore = context.RequestServices.GetRequiredService<PersonalSite.Infrastructure.Services.RequestTraceStore>();
    using var activity = PersonalSite.Infrastructure.Services.RequestTraceStore.Source.StartActivity("http.request", System.Diagnostics.ActivityKind.Server);
    if (activity is not null)
    {
        context.Items["ps-trace-id"] = activity.TraceId.ToString();
        // EF child spans: listen via the same source family is not possible for EF's own
        // source; EF activities flow as children of the ambient activity and are
        // recorded by the store listener when sampled through its source only.
        // To capture real EF timings we also start/stop is handled there.
        _ = traceStore;
    }
    await next();
});

// Route matching span (starts before, ends right after UseRouting).
app.Use(async (context, next) =>
{
    context.Items["ps-routing-span"] = PersonalSite.Infrastructure.Services.RequestTraceStore.Source
        .StartActivity("routing", System.Diagnostics.ActivityKind.Internal);
    await next();
});
app.UseRouting();

// Page processing span: everything the endpoint runs to build the response.
app.Use(async (context, next) =>
{
    if (context.Items.Remove("ps-routing-span", out var routing) && routing is System.Diagnostics.Activity routingSpan)
        routingSpan.Dispose();
    using var pageSpan = PersonalSite.Infrastructure.Services.RequestTraceStore.Source
        .StartActivity("render", System.Diagnostics.ActivityKind.Internal);
    await next();
});

app.UseMiddleware<VisitTrackingMiddleware>();

app.UseAuthentication();
app.UseAuthorization();

app.UseAntiforgery();
app.UseRateLimiter();
app.UseOutputCache();

app.MapStaticAssets();

// Serve uploaded files from App_Data/uploads
var uploadsDir = Path.Combine(app.Environment.ContentRootPath, "App_Data", "uploads");
Directory.CreateDirectory(uploadsDir);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(uploadsDir),
    RequestPath = "/uploads"
});

// ---------- Health ----------
app.MapHealthChecks("/health");

// ---------- Public read-only API ----------
app.MapGet("/api/search/posts", async (string? q, string? tag, string? category, IBlogService blog) =>
{
    var results = await blog.GetPublishedAsync(tag: tag, category: category, search: q);
    return Results.Json(results);
}).WithTags("search");

app.MapGet("/api/public/stats", async (IStatsService stats) =>
    {
        var dto = await stats.GetPublicStatsAsync();
        return Results.Json(dto, statusCode: 200);
    })
    .CacheOutput(o => o.Expire(TimeSpan.FromSeconds(15)))
    .WithTags("public");

// Career item technical detail: admin-uploaded HTML plus an optional classic JS.
// The CSP sandbox (no allow-same-origin) gives the page an opaque origin, so its
// scripts can't read site cookies, storage or the admin session — even when the
// page is opened directly instead of inside the modal iframe.
app.MapGet("/career/{key}", async (string key, HttpContext http, IAboutMeService about) =>
{
    var me = await about.GetAsync();
    var job = me?.WorkExperiences.FirstOrDefault(w =>
        !string.IsNullOrWhiteSpace(w.Key) && string.Equals(w.Key, key, StringComparison.OrdinalIgnoreCase));
    if (job is null || string.IsNullOrWhiteSpace(job.DetailHtml))
        return Results.NotFound();

    http.Response.Headers["Content-Security-Policy"] = "sandbox allow-scripts";
    http.Response.Headers["X-Content-Type-Options"] = "nosniff";
    http.Response.Headers["Cache-Control"] = "no-store";

    var html = job.DetailHtml;
    if (!string.IsNullOrWhiteSpace(job.DetailCss))
    {
        // Uploaded stylesheet goes last in <head> so it can override defaults.
        var keyPath = Uri.EscapeDataString(job.Key!);
        var link = $"<link rel=\"stylesheet\" href=\"/career/{keyPath}/style.css\">";
        var headEnd = html.LastIndexOf("</head>", StringComparison.OrdinalIgnoreCase);
        html = headEnd >= 0 ? html.Insert(headEnd, link) : link + html;
    }
    if (!string.IsNullOrWhiteSpace(job.DetailJs))
    {
        // Classic script, injected before </body> so it runs after the markup.
        var tag = $"<script src=\"/career/{Uri.EscapeDataString(job.Key!)}/script.js\" defer></script>";
        var at = html.LastIndexOf("</body>", StringComparison.OrdinalIgnoreCase);
        html = at >= 0 ? html.Insert(at, tag) : html + tag;
    }
    return Results.Content(html, "text/html; charset=utf-8");
});

app.MapGet("/career/{key}/script.js", async (string key, HttpContext http, IAboutMeService about) =>
{
    var me = await about.GetAsync();
    var job = me?.WorkExperiences.FirstOrDefault(w =>
        !string.IsNullOrWhiteSpace(w.Key) && string.Equals(w.Key, key, StringComparison.OrdinalIgnoreCase));
    if (job is null || string.IsNullOrWhiteSpace(job.DetailHtml) || string.IsNullOrWhiteSpace(job.DetailJs))
        return Results.NotFound();

    http.Response.Headers["Content-Security-Policy"] = "sandbox allow-scripts";
    http.Response.Headers["X-Content-Type-Options"] = "nosniff";
    http.Response.Headers["Cache-Control"] = "no-store";
    return Results.Content(job.DetailJs, "text/javascript; charset=utf-8");
});

app.MapGet("/career/{key}/style.css", async (string key, HttpContext http, IAboutMeService about) =>
{
    var me = await about.GetAsync();
    var job = me?.WorkExperiences.FirstOrDefault(w =>
        !string.IsNullOrWhiteSpace(w.Key) && string.Equals(w.Key, key, StringComparison.OrdinalIgnoreCase));
    if (job is null || string.IsNullOrWhiteSpace(job.DetailHtml) || string.IsNullOrWhiteSpace(job.DetailCss))
        return Results.NotFound();

    http.Response.Headers["Content-Security-Policy"] = "sandbox allow-scripts";
    http.Response.Headers["X-Content-Type-Options"] = "nosniff";
    http.Response.Headers["Cache-Control"] = "no-store";
    return Results.Content(job.DetailCss, "text/css; charset=utf-8");
});

// Creative board HTML cards: admin-authored pages, served sandboxed like the
// career detail pages above (no allow-same-origin, so scripts cannot reach
// site cookies, storage, or the admin session).
app.MapGet("/board/{key}", async (string key, HttpContext http, BoardStore board) =>
{
    var cards = await board.GetAsync();
    var card = cards.FirstOrDefault(c =>
        c.Type == "html" && string.Equals(c.Key, key, StringComparison.OrdinalIgnoreCase)
        && !string.IsNullOrWhiteSpace(c.Html));
    if (card is null) return Results.NotFound();
    http.Response.Headers["Content-Security-Policy"] = "sandbox allow-scripts";
    http.Response.Headers["X-Content-Type-Options"] = "nosniff";
    http.Response.Headers["Cache-Control"] = "no-store";
    // Center the admin page in the frame at every size: the body is a grid
    // that centers its children, short pages sit in the middle, and a
    // taller-than-frame child is capped (it still scrolls inside its own
    // frame box). Body/html rules in the page itself are left alone.
    var html = card.Html!;
    var center = "<style id=\"board-center\">body{display:grid!important;place-items:center!important;min-height:100dvh;margin:0!important}body>*{max-height:100dvh;max-width:100%}</style>";
    var headEnd = html.LastIndexOf("</head>", StringComparison.OrdinalIgnoreCase);
    html = headEnd >= 0 ? html.Insert(headEnd, center) : center + html;
    return Results.Content(html, "text/html; charset=utf-8");
});

// Old index-based links redirect to the stable key URL.
app.MapGet("/career-detail/{index:int}", async (int index, IAboutMeService about) =>
{
    var me = await about.GetAsync();
    if (me is null || index < 0 || index >= me.WorkExperiences.Count)
        return Results.NotFound();
    var job = me.WorkExperiences[index];
    if (string.IsNullOrWhiteSpace(job.DetailHtml) || string.IsNullOrWhiteSpace(job.Key))
        return Results.NotFound();
    return Results.Redirect($"/career/{job.Key}");
});

app.MapGet("/api/trace/{id}", (string id, PersonalSite.Infrastructure.Services.RequestTraceStore store) =>
{
    var data = store.Get(id);
    if (data is null) return Results.NotFound();
    return Results.Json(new
    {
        status = data.Status,
        totalMs = Math.Round(data.TotalMs, 1),
        spans = data.Spans.Select(s => new { name = s.Name, kind = s.Kind, startMs = Math.Round(s.StartMs, 1), durationMs = Math.Round(s.DurationMs, 1), explanation = s.Explanation })
    });
}).RequireRateLimiting("trace").WithTags("trace");

app.MapPost("/api/contact",
        async (HttpContext http, IContactService contact) =>
        {
            var form = await http.Request.ReadFormAsync();

            // Honeypot: real users never fill this hidden field.
            if (!string.IsNullOrWhiteSpace(form["website"]))
                return Results.Redirect("/contact?status=sent");

            var result = await contact.SubmitAsync(
                form["name"].ToString(), form["email"].ToString(), form["message"].ToString(), form["subject"].ToString());
            return result.Success
                ? Results.Redirect("/contact?status=sent")
                : Results.Redirect($"/contact?status=error&message={Uri.EscapeDataString(result.Message)}");
        })
    .DisableAntiforgery() // protected by honeypot + per-IP rate limiting
    .RequireRateLimiting("contact");

app.MapPost("/api/posts/{slug}/vote",
        async (string slug, HttpContext http, IBlogService blog) =>
        {
            var form = await http.Request.ReadFormAsync();
            var isLike = form["action"].ToString() == "like";

            var visitorId = http.Request.Cookies["ps_vid"];
            if (string.IsNullOrEmpty(visitorId))
                return Results.Json(new { ok = false },
                    statusCode: StatusCodes.Status400BadRequest);

            var (found, likes, dislikes, yourVote) =
                await blog.VoteAsync(slug, Hashing.Sha256(visitorId), isLike);

            return found
                ? Results.Json(new { ok = true, likes, dislikes, yourVote })
                : Results.NotFound();
        });

app.MapPost("/api/posts/{slug}/comments",
        async (string slug, HttpContext http, IBlogService blog, SiteDbContext db) =>
        {
            var form = await http.Request.ReadFormAsync();
            var post = await blog.GetPublishedBySlugAsync(slug);
            if (post is null) return Results.NotFound();

            var author = (form["author"].ToString()).Trim();
            var body = (form["body"].ToString()).Trim();
            if (author.Length is < 2 or > 60 || body.Length is < 3 or > 1000)
                return Results.Redirect($"/blog/{slug}#comments");

            db.Comments.Add(new Comment
            {
                BlogPostId = post.Id,
                AuthorName = author,
                Body = body,
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
            return Results.Redirect($"/blog/{slug}#comments");
        })
    .RequireRateLimiting("comments");

// ---------- Newsletter (footer form) ----------
app.MapPost("/api/newsletter",
        async (HttpContext http, SiteDbContext db) =>
        {
            var form = await http.Request.ReadFormAsync();

            // Honeypot: bots fill the hidden field — pretend success and move on.
            if (!string.IsNullOrWhiteSpace(form["website"]))
                return Results.Json(new { ok = true, message = "عضویت شما ثبت شد." });

            var email = form["email"].ToString().Trim().ToLowerInvariant();
            try { _ = new System.Net.Mail.MailAddress(email); }
            catch
            {
                return Results.Json(new { ok = false, message = "ایمیل معتبر نیست." },
                    statusCode: StatusCodes.Status400BadRequest);
            }

            db.Subscribers.Add(new Subscriber { Email = email, CreatedAt = DateTime.UtcNow });
            try
            {
                await db.SaveChangesAsync();
                return Results.Json(new { ok = true, message = "عضویت شما ثبت شد؛ ممنون!" });
            }
            catch (DbUpdateException)
            {
                // Unique index hit → already subscribed. Treat as success with a hint.
                return Results.Json(new { ok = true, message = "این ایمیل قبلاً عضو شده بود." });
            }
        });

// ---------- Admin posts (POST create / PUT update) ----------
// ---------- Chunked large-file upload (admin / post attachments) ----------
app.MapPost("/uploads/init",
    async (InitUploadRequest req, UploadSessionStore store, IWebHostEnvironment env) =>
    {
        var uploadId = Guid.NewGuid().ToString("N");
        var dir = Path.Combine(env.ContentRootPath, "App_Data", "uploads");
        Directory.CreateDirectory(dir);
        var fp = Path.Combine(dir, uploadId + ".part");
        using var fs = new FileStream(fp, FileMode.Create, FileAccess.Write);
        fs.SetLength(req.TotalSizeBytes);
        var chunks = (int)Math.Ceiling(req.TotalSizeBytes / (double)req.ChunkSizeBytes);
        store.Add(new UploadSession
        {
            Id = uploadId,
            FilePath = fp,
            OriginalFileName = req.FileName,
            TotalSizeBytes = req.TotalSizeBytes,
            ChunkSizeBytes = req.ChunkSizeBytes,
            TotalChunks = chunks,
            ReceivedChunks = new bool[chunks]
        });
        return Results.Ok(new { uploadId, totalChunks = chunks });
    })
    .DisableAntiforgery()
    .RequireAuthorization();

app.MapPut("/uploads/{uploadId}/chunks/{chunkIndex:int}",
    async (string uploadId, int chunkIndex, HttpRequest request, UploadSessionStore store) =>
    {
        if (!store.TryGet(uploadId, out var session) || chunkIndex < 0 || chunkIndex >= session.TotalChunks)
            return Results.NotFound();
        long offset = (long)chunkIndex * session.ChunkSizeBytes;
        using var handle = File.OpenHandle(session.FilePath, mode: FileMode.Open, access: FileAccess.Write, share: FileShare.ReadWrite, options: FileOptions.Asynchronous);
        var buffer = ArrayPool<byte>.Shared.Rent(81920);
        try
        {
            var reader = request.BodyReader;
            long pos = 0;
            while (true)
            {
                var res = await reader.ReadAsync();
                var buf = res.Buffer;
                foreach (var seg in buf)
                {
                    byte[] segBytes = seg.ToArray();
                    int written = 0;
                    while (written < segBytes.Length)
                    {
                        int copy = Math.Min(buffer.Length, segBytes.Length - written);
                        byte[] chunk = new byte[copy];
                        Buffer.BlockCopy(segBytes, written, chunk, 0, copy);
                        await RandomAccess.WriteAsync(handle, chunk.AsMemory(0, copy), offset + pos);
                        pos += copy;
                        written += copy;
                    }
                }
                reader.AdvanceTo(buf.End);
                if (res.IsCompleted) break;
            }
            await reader.CompleteAsync();
        }
        finally { ArrayPool<byte>.Shared.Return(buffer); }
        lock (session.Lock) session.ReceivedChunks[chunkIndex] = true;
        return Results.Ok();
    })
    .DisableAntiforgery()
    .RequireAuthorization();

app.MapPost("/uploads/{uploadId}/finalize",
    async (string uploadId, UploadSessionStore store) =>
    {
        if (!store.TryGet(uploadId, out var session)) return Results.NotFound();
        bool ok;
        lock (session.Lock) ok = session.ReceivedChunks.All(x => x);
        if (!ok) return Results.BadRequest("missing chunks");
        using var h = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buf = ArrayPool<byte>.Shared.Rent(1024 * 1024);
        try
        {
            await using var fs = new FileStream(session.FilePath, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize: 0, useAsync: true);
            int r;
            while ((r = await fs.ReadAsync(buf.AsMemory(0, buf.Length))) > 0) h.AppendData(buf, 0, r);
        }
        finally { ArrayPool<byte>.Shared.Return(buf); }
        var hash = Convert.ToHexString(h.GetHashAndReset()).ToLower();
        var ext = Path.GetExtension(session.OriginalFileName);
        var finalPath = session.FilePath.Replace(".part", "") + ext;
        File.Move(session.FilePath, finalPath, overwrite: true);
        var url = $"/uploads/{Path.GetFileName(finalPath)}";
        return Results.Ok(new { ok = true, sha256 = hash, url });
    })
    .DisableAntiforgery()
    .RequireAuthorization();

// ---------- Admin REST: Posts ----------
app.MapPost("/api/admin/posts",
        async (HttpContext http, IBlogService blog, SiteDbContext db) =>
        {
            var form = await http.Request.ReadFormAsync();
            var post = new BlogPost
            {
                Title = form["title"].ToString(),
                ContentMarkdown = form["content"].ToString(),
                Tags = form["tags"].ToString().Split(',', StringSplitOptions.RemoveEmptyEntries).Select(t => t.Trim()).ToList(),
                IsPublished = bool.TryParse(form["published"].ToString(), out var p) && p,
                IsFeatured = bool.TryParse(form["featured"].ToString(), out var f) && f
            };
            post = await blog.SaveAsync(post);
            return Results.Json(new { ok = true, id = post.Id });
        })
    .DisableAntiforgery()
    .RequireAuthorization();

app.MapPut("/api/admin/posts/{id:int}",
        async (int id, HttpContext http, IBlogService blog, SiteDbContext db) =>
        {
            var form = await http.Request.ReadFormAsync();
            var post = await blog.GetByIdAsync(id);
            if (post == null) return Results.NotFound();
            var updated = new BlogPost
            {
                Id = id,
                Title = form["title"].ToString() != "" ? form["title"].ToString() : post.Title,
                ContentMarkdown = form["content"].ToString() != "" ? form["content"].ToString() : post.ContentMarkdown,
                Tags = form["tags"].ToString() != "" ? form["tags"].ToString().Split(',', StringSplitOptions.RemoveEmptyEntries).Select(t => t.Trim()).ToList() : post.Tags,
                IsPublished = bool.TryParse(form["published"].ToString(), out var p) ? p : post.IsPublished,
                IsFeatured = bool.TryParse(form["featured"].ToString(), out var f) ? f : post.IsFeatured
            };
            await blog.SaveAsync(updated);
            return Results.Json(new { ok = true, id });
        })
    .DisableAntiforgery()
    .RequireAuthorization();

// ---------- RSS ----------
app.MapGet("/rss.xml",
        async (HttpContext http, IBlogService blog, RssFeedService rss, IOptions<SiteOptions> options) =>
        {
            var posts = await blog.GetPublishedAsync();
            var baseUrl = $"{http.Request.Scheme}://{http.Request.Host}";
            var items = posts.Select(p => new RssItem(p.Title, p.Slug, p.Summary, p.PublishedAt));
            var xml = rss.Build(items, options.Value.Brand, baseUrl);
            return Results.Text(xml, "application/rss+xml; charset=utf-8");
        })
    .CacheOutput(o => o.Expire(TimeSpan.FromMinutes(10)));

// ---------- Admin login (form POST) ----------
// Plain HTML form submission, so the login works even before the Blazor
// interactive circuit has connected. Lives at /api/admin/login to avoid
// colliding with the auto-generated POST endpoint for the Login.razor page.
app.MapPost("/api/admin/login",
        async (HttpContext http, SignInManager<IdentityUser> signInManager) =>
        {
            var form = await http.Request.ReadFormAsync();
            var email = (form["Email"].ToString() ?? "").Trim();
            var password = form["Password"].ToString() ?? "";
            var returnUrl = form["ReturnUrl"].ToString();

            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                return Results.Redirect("/admin/login?error=empty");
            }

            var result = await signInManager.PasswordSignInAsync(
                email, password, isPersistent: true, lockoutOnFailure: true);

            if (result.Succeeded)
            {
                var target = !string.IsNullOrWhiteSpace(returnUrl) && returnUrl.StartsWith("/")
                    ? returnUrl
                    : "/admin/posts";
                return Results.Redirect(target);
            }

            if (result.IsLockedOut)
                return Results.Redirect("/admin/login?error=locked");

            return Results.Redirect("/admin/login?error=invalid");
        })
    .DisableAntiforgery(); // login is the page that issues the cookie; antiforgery here
                          // would prevent the very first login and the form has no token yet.

// ---------- Admin logout ----------
app.MapPost("/account/logout",
        async (SignInManager<IdentityUser> signInManager) =>
        {
            await signInManager.SignOutAsync();
            return Results.Redirect("/");
        })
    .RequireAuthorization();

// ---------- Razor components ----------
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// ---------- Migrate + seed on startup ----------
using (var scope = app.Services.CreateScope())
{
    var seeder = new DataSeeder(scope.ServiceProvider.GetRequiredService<IServiceScopeFactory>(),
        scope.ServiceProvider.GetRequiredService<IConfiguration>(),
        scope.ServiceProvider.GetRequiredService<ILogger<DataSeeder>>());
    await seeder.SeedAsync();
}

// The admin-chosen palette is read once here and kept in memory for every request.
app.Services.GetRequiredService<PersonalSite.Infrastructure.Services.ThemeStore>().Initialize();

app.MapPost("/api/admin/restore-db", async (ClaimsPrincipal user, HttpContext http, IHostEnvironment env) =>
{
    if (!user.IsInRole("Admin")) return Results.Forbid();
    var file = http.Request.Form.Files.GetFile("backup");
    if (file == null || file.Length == 0) return Results.BadRequest(new { error = "No file uploaded" });
    var dbPath = Path.Combine(env.ContentRootPath, "App_Data", "personal_site.db");
    var backupPath = dbPath + ".bak";
    try
    {
        if (File.Exists(dbPath)) File.Move(dbPath, backupPath, overwrite: true);
        await using var stream = File.Create(dbPath);
        await file.CopyToAsync(stream);
        return Results.Redirect("/admin/backup?status=restored");
    }
    catch (Exception ex)
    {
        if (File.Exists(backupPath) && !File.Exists(dbPath)) File.Move(backupPath, dbPath, overwrite: true);
        return Results.Redirect($"/admin/backup?status=error&msg={Uri.EscapeDataString(ex.Message)}");
    }
}).RequireAuthorization();

app.MapGet("/api/admin/backup-db", (ClaimsPrincipal user, IHostEnvironment env) =>
{
    if (!user.IsInRole("Admin")) return Results.Forbid();
    var dbPath = Path.Combine(env.ContentRootPath, "App_Data", "personal_site.db");
    if (!File.Exists(dbPath)) return Results.NotFound(new { error = "DB file not found" });
    var fileBytes = File.ReadAllBytes(dbPath);
    var fileName = $"personal-site-backup-{DateTime.Now:yyyyMMdd-HHmmss}.db";
    return Results.File(fileBytes, "application/octet-stream", fileName);
}).RequireAuthorization();

app.Run();

public partial class Program;
