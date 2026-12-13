using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using PersonalSite.Application;
using PersonalSite.Domain;
using PersonalSite.Infrastructure.Data;

namespace PersonalSite.Infrastructure.Services;

public class SkillService(SiteDbContext db) : ISkillService
{
    private static readonly Regex HexColor = new("^#[0-9A-F]{6}$", RegexOptions.Compiled);

    public async Task<List<SkillCategory>> GetAsync(bool visibleOnly = false, CancellationToken ct = default)
    {
        var query = db.SkillCategories.Include(c => c.Items).AsNoTracking();
        if (visibleOnly) query = query.Where(c => c.IsVisible);

        var categories = await query
            .OrderBy(c => c.SortOrder).ThenBy(c => c.Id)
            .ToListAsync(ct);

        foreach (var category in categories)
            category.Items = category.Items.OrderBy(i => i.SortOrder).ThenBy(i => i.Id).ToList();

        return categories;
    }

    public async Task SaveAsync(List<SkillCategory> categories, CancellationToken ct = default)
    {
        // Validate everything before touching the database.
        foreach (var category in categories)
        {
            category.Name = category.Name.Trim();
            if (category.Name.Length == 0)
                throw new InvalidOperationException("نام دسته نمی‌تواند خالی باشد.");
            category.Color = NormalizeColor(category.Color, required: true)!;

            foreach (var item in category.Items)
            {
                item.Name = item.Name.Trim();
                if (item.Name.Length == 0)
                    throw new InvalidOperationException($"نام مهارت در دستهٔ «{category.Name}» نمی‌تواند خالی باشد.");
                item.Color = NormalizeColor(item.Color, required: false);
            }
        }

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var existingCategories = await db.SkillCategories.Include(c => c.Items).ToListAsync(ct);
        var existingItems = existingCategories.SelectMany(c => c.Items).ToDictionary(i => i.Id);

        var keptCategoryIds = categories.Where(c => c.Id > 0).Select(c => c.Id).ToHashSet();
        db.SkillCategories.RemoveRange(existingCategories.Where(c => !keptCategoryIds.Contains(c.Id)));

        var keptItemIds = categories.SelectMany(c => c.Items).Where(i => i.Id > 0).Select(i => i.Id).ToHashSet();
        db.SkillItems.RemoveRange(existingItems.Values.Where(i => !keptItemIds.Contains(i.Id)));

        for (var categoryIndex = 0; categoryIndex < categories.Count; categoryIndex++)
        {
            var incoming = categories[categoryIndex];
            var category = incoming.Id > 0
                ? existingCategories.FirstOrDefault(c => c.Id == incoming.Id)
                : null;
            if (category is null)
            {
                category = new SkillCategory();
                db.SkillCategories.Add(category);
            }

            category.Name = incoming.Name;
            category.Color = incoming.Color;
            category.SortOrder = categoryIndex;
            category.IsVisible = incoming.IsVisible;

            for (var itemIndex = 0; itemIndex < incoming.Items.Count; itemIndex++)
            {
                var incomingItem = incoming.Items[itemIndex];
                existingItems.TryGetValue(incomingItem.Id, out var item);
                if (item is null)
                {
                    item = new SkillItem();
                    db.SkillItems.Add(item);
                }

                item.Name = incomingItem.Name;
                item.Color = incomingItem.Color;
                item.SortOrder = itemIndex;
                // Navigation (not CategoryId) so a moved item is repointed by EF fixup.
                item.Category = category;
            }
        }

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    /// <summary>Accepts #RGB / #RRGGBB (with or without #), stores #RRGGBB.</summary>
    private static string? NormalizeColor(string? raw, bool required)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            if (required) throw new InvalidOperationException("رنگ دسته نمی‌تواند خالی باشد.");
            return null;
        }

        var value = raw.Trim();
        if (!value.StartsWith('#')) value = "#" + value;
        if (Regex.IsMatch(value, "^#[0-9A-Fa-f]{3}$"))
            value = $"#{value[1]}{value[1]}{value[2]}{value[2]}{value[3]}{value[3]}";
        value = value.ToUpperInvariant();

        if (!HexColor.IsMatch(value))
            throw new InvalidOperationException($"رنگ «{raw}» معتبر نیست؛ کد رنگ باید مثل #1F63D6 باشد.");

        return value;
    }
}
