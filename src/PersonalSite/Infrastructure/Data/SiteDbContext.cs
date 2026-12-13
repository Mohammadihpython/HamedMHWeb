using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PersonalSite.Domain;

namespace PersonalSite.Infrastructure.Data;

public class SiteDbContext(DbContextOptions<SiteDbContext> options)
    : IdentityDbContext<IdentityUser>(options)
{
    public DbSet<BlogPost> BlogPosts => Set<BlogPost>();
    public DbSet<BlogCategory> BlogCategories => Set<BlogCategory>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectCategory> ProjectCategories => Set<ProjectCategory>();
    public DbSet<ContactMessage> ContactMessages => Set<ContactMessage>();
    public DbSet<SiteVisit> SiteVisits => Set<SiteVisit>();
    public DbSet<Subscriber> Subscribers => Set<Subscriber>();
    public DbSet<PostVote> PostVotes => Set<PostVote>();
    public DbSet<AboutMe> AboutMe => Set<AboutMe>();
    public DbSet<SiteSettings> SiteSettings => Set<SiteSettings>();
    public DbSet<PostVisit> PostVisits => Set<PostVisit>();
    public DbSet<SkillCategory> SkillCategories => Set<SkillCategory>();
    public DbSet<SkillItem> SkillItems => Set<SkillItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<BlogPost>(e =>
        {
            e.HasIndex(x => x.Slug).IsUnique();
            e.HasIndex(x => new { x.IsPublished, x.PublishedAt });
            e.Property(x => x.Title).HasMaxLength(200);
            e.Property(x => x.Summary).HasMaxLength(500);
            e.HasMany(x => x.Comments).WithOne(c => c.BlogPost!).HasForeignKey(c => c.BlogPostId);
            e.HasOne(x => x.Category).WithMany(c => c.Posts).HasForeignKey(x => x.CategoryId)
                .OnDelete(DeleteBehavior.SetNull);
            e.OwnsMany(x => x.TableOfContents, toc =>
            {
                toc.ToJson();
                toc.Property(t => t.Id).ValueGeneratedNever();
                toc.Property(t => t.Text).HasMaxLength(300);
            });
        });

        modelBuilder.Entity<BlogCategory>(e =>
        {
            e.HasIndex(x => x.Slug).IsUnique();
            e.Property(x => x.Name).HasMaxLength(100);
            e.Property(x => x.Slug).HasMaxLength(100);
            e.Property(x => x.Description).HasMaxLength(300);
            e.Property(x => x.AccentColor).HasMaxLength(20);
            e.Property(x => x.IconName).HasMaxLength(40);
        });

        modelBuilder.Entity<ProjectCategory>(e =>
        {
            e.HasIndex(x => x.Slug).IsUnique();
            e.Property(x => x.Name).HasMaxLength(100);
            e.Property(x => x.Slug).HasMaxLength(100);
        });

        modelBuilder.Entity<Project>(e =>
        {
            e.HasIndex(x => x.Slug).IsUnique();
            e.Property(x => x.Title).HasMaxLength(120);
        });

        modelBuilder.Entity<ContactMessage>(e =>
        {
            e.HasIndex(x => new { x.IsRead, x.CreatedAt });
            e.Property(x => x.Email).HasMaxLength(200);
            e.Property(x => x.Name).HasMaxLength(100);
        });

        modelBuilder.Entity<SiteVisit>(e =>
        {
            e.HasIndex(x => x.CreatedAt);
            e.HasIndex(x => new { x.CreatedAt, x.Path });
            e.Property(x => x.Path).HasMaxLength(300);
            e.Property(x => x.IpHash).HasMaxLength(64);
            e.Property(x => x.VisitorIdHash).HasMaxLength(64);
        });

        modelBuilder.Entity<Subscriber>(e =>
        {
            e.HasIndex(x => x.Email).IsUnique();
            e.Property(x => x.Email).HasMaxLength(200);
        });

        modelBuilder.Entity<PostVote>(e =>
        {
            // One vote per visitor per post.
            e.HasIndex(x => new { x.BlogPostId, x.VisitorIdHash }).IsUnique();
            e.Property(x => x.VisitorIdHash).HasMaxLength(64);
        });

        modelBuilder.Entity<AboutMe>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Bio).HasMaxLength(2000);
            e.OwnsMany(x => x.WorkExperiences, w =>
            {
                w.ToJson();
                w.Property(x => x.Title).HasMaxLength(200);
                w.Property(x => x.Description).HasMaxLength(1000);
            });
        });

        modelBuilder.Entity<SkillCategory>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(80);
            e.Property(x => x.Color).HasMaxLength(20);
            e.HasMany(x => x.Items).WithOne(i => i.Category!).HasForeignKey(i => i.CategoryId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SkillItem>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(80);
            e.Property(x => x.Color).HasMaxLength(20);
        });

        modelBuilder.Entity<SiteSettings>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.GitHubUrl).HasMaxLength(500);
            e.Property(x => x.LinkedInUrl).HasMaxLength(500);
            e.Property(x => x.TwitterUrl).HasMaxLength(500);
            e.Property(x => x.TelegramUrl).HasMaxLength(500);
            e.Property(x => x.InstagramUrl).HasMaxLength(500);
            e.Property(x => x.Theme).HasMaxLength(32).HasDefaultValue("sage");
        });

        modelBuilder.Entity<PostVisit>(e =>
        {
            e.HasIndex(x => new { x.BlogPostId, x.IpHash });
            e.HasIndex(x => x.CreatedAt);
            e.Property(x => x.IpHash).HasMaxLength(64);
            e.HasOne(x => x.BlogPost).WithMany().HasForeignKey(x => x.BlogPostId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
