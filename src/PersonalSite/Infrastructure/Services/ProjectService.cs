using Microsoft.EntityFrameworkCore;
using PersonalSite.Application;
using PersonalSite.Domain;
using PersonalSite.Infrastructure.Data;

namespace PersonalSite.Infrastructure.Services;

public class ProjectService(SiteDbContext db) : IProjectService
{
    public async Task<List<ProjectItem>> GetVisibleAsync(string? category = null, bool includeArchived = true,
        CancellationToken ct = default)
    {
        var query = db.Projects.AsNoTracking().AsQueryable();

        if (!includeArchived)
            query = query.Where(p => p.Status == ProjectStatus.Active);

        if (!string.IsNullOrWhiteSpace(category) && category != "all")
            query = query.Where(p => p.Category == category);

        // SPEC bug 6: a project needs a title and a description to be public.
        var projects = await query
            .Where(p => p.Title != "" && p.Description != "" && p.Slug != "")
            .OrderBy(p => p.Order).ThenBy(p => p.Id)
            .ToListAsync(ct);
        return projects.Select(ToItem).ToList();
    }

    public async Task<ProjectItem?> GetBySlugAsync(string slug, CancellationToken ct = default)
    {
        var p = await db.Projects.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Slug == slug && x.Title != "" && x.Description != "", ct);
        return p is null ? null : ToItem(p);
    }

    private static ProjectItem ToItem(Project p) => new(
        p.Id, TextHelpers.CleanTitle(p.Title), p.Slug, p.Description, p.TechStack, p.Category, p.IconName,
        p.RepoUrl, p.DemoUrl, p.Status == ProjectStatus.Active ? "active" : "archived",
        p.IsFeatured, TextHelpers.InferDiagram(p), p.Problem, p.Solution,
        TextHelpers.ParseDecisions(p.DecisionsJson), p.Result, p.RelatedPostSlug);

    public async Task<List<string>> GetCategoriesAsync(CancellationToken ct = default) =>
        await db.ProjectCategories.AsNoTracking()
            .OrderBy(c => c.Order).ThenBy(c => c.Name)
            .Select(c => c.Slug)
            .ToListAsync(ct);

    public Task<List<Project>> GetAllForAdminAsync(CancellationToken ct = default) =>
        db.Projects.AsNoTracking().OrderBy(p => p.Order).ToListAsync(ct);

    public async Task<Project> SaveAsync(Project project, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(project.Slug))
            project.Slug = project.Title.Trim().ToLowerInvariant().Replace(' ', '-');

        if (project.Id == 0)
            db.Projects.Add(project);
        else
            db.Projects.Update(project);

        await db.SaveChangesAsync(ct);
        return project;
    }

    public async Task<List<ProjectCategory>> GetAllCategoriesAsync(CancellationToken ct = default) =>
        await db.ProjectCategories.AsNoTracking().OrderBy(c => c.Order).ThenBy(c => c.Name).ToListAsync(ct);

    public async Task<ProjectCategory> SaveCategoryAsync(ProjectCategory category, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(category.Slug))
            category.Slug = category.Name.Trim().ToLowerInvariant().Replace(' ', '-');

        if (category.Id == 0)
            db.ProjectCategories.Add(category);
        else
            db.ProjectCategories.Update(category);

        await db.SaveChangesAsync(ct);
        return category;
    }

    public async Task DeleteCategoryAsync(int id, CancellationToken ct = default) =>
        await db.ProjectCategories.Where(c => c.Id == id).ExecuteDeleteAsync(ct);

    public async Task DeleteAsync(int id, CancellationToken ct = default) =>
        await db.Projects.Where(p => p.Id == id).ExecuteDeleteAsync(ct);
}
