namespace PersonalSite.Infrastructure.Services;

/// <summary>
/// The public resume file. It lives in App_Data/uploads (already served at
/// /uploads), so the site can link to it without a database change.
/// </summary>
public sealed class ResumeStore(IWebHostEnvironment env)
{
    private static readonly string[] Allowed = [".pdf", ".doc", ".docx"];
    private readonly string _dir = Path.Combine(env.ContentRootPath, "App_Data", "uploads");

    public (string FileName, long SizeBytes, DateTime UpdatedUtc)? Get()
    {
        try
        {
            if (!Directory.Exists(_dir)) return null;
            var file = Directory.EnumerateFiles(_dir, "resume.*").FirstOrDefault();
            if (file is null) return null;
            var info = new FileInfo(file);
            return (info.Name, info.Length, info.LastWriteTimeUtc);
        }
        catch { return null; }
    }

    public string? Url => Get() is { FileName: var name } ? "/uploads/" + name : null;

    public async Task<string> SaveAsync(Stream stream, string originalName, CancellationToken ct = default)
    {
        var ext = Path.GetExtension(originalName).ToLowerInvariant();
        if (!Allowed.Contains(ext))
            throw new InvalidOperationException("فقط فایل PDF یا Word (doc, docx) مجاز است.");

        Directory.CreateDirectory(_dir);
        foreach (var old in Directory.EnumerateFiles(_dir, "resume.*")) File.Delete(old);

        var name = "resume" + ext;
        await using (var target = File.Create(Path.Combine(_dir, name)))
            await stream.CopyToAsync(target, ct);

        return "/uploads/" + name;
    }

    public void Delete()
    {
        if (!Directory.Exists(_dir)) return;
        foreach (var file in Directory.EnumerateFiles(_dir, "resume.*")) File.Delete(file);
    }
}
