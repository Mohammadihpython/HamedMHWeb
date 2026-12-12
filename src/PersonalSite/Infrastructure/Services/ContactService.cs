using System.ComponentModel.DataAnnotations;
using System.Net;
using Microsoft.EntityFrameworkCore;
using PersonalSite.Application;
using PersonalSite.Domain;
using PersonalSite.Infrastructure.Data;

namespace PersonalSite.Infrastructure.Services;

public class ContactService(SiteDbContext db) : IContactService
{
    private const int MaxMessageLength = 4000;

    public async Task<ContactResult> SubmitAsync(string name, string email, string message, string? subject = null,
        CancellationToken ct = default)
    {
        // Server-side validation — never trust the client.
        name = WebUtility.HtmlEncode((name ?? string.Empty).Trim());
        email = (email ?? string.Empty).Trim();
        message = (message ?? string.Empty).Trim();

        if (name.Length is < 2 or > 100)
            return new ContactResult(false, "نام باید بین ۲ تا ۱۰۰ کاراکتر باشد.");
        if (!new EmailAddressAttribute().IsValid(email))
            return new ContactResult(false, "ایمیل معتبر نیست.");
        if (message.Length is < 10 or > MaxMessageLength)
            return new ContactResult(false, "متن پیام باید بین ۱۰ تا ۴۰۰۰ کاراکتر باشد.");

        db.ContactMessages.Add(new ContactMessage
        {
            Name = name,
            Email = email,
            Subject = string.IsNullOrWhiteSpace(subject) ? null : WebUtility.HtmlEncode(subject.Trim().Length > 150 ? subject.Trim()[..150] : subject.Trim()),
            Message = message,
            CreatedAt = DateTime.UtcNow,
            IsRead = false
        });
        await db.SaveChangesAsync(ct);

        return new ContactResult(true, "پیام شما ثبت شد. خیلی زود جواب می‌دم!");
    }

    public Task<int> GetUnreadCountAsync(CancellationToken ct = default) =>
        db.ContactMessages.AsNoTracking().CountAsync(m => !m.IsRead, ct);

    public Task<List<ContactMessage>> GetAllAsync(CancellationToken ct = default) =>
        db.ContactMessages.AsNoTracking()
            .OrderByDescending(m => m.CreatedAt)
            .Take(500)
            .ToListAsync(ct);

    public Task SetReadAsync(int id, bool isRead, CancellationToken ct = default) =>
        db.ContactMessages.Where(m => m.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsRead, isRead), ct);
}
