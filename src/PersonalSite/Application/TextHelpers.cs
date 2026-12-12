using System.Text.Json;
using System.Text.RegularExpressions;
using Markdig;
using PersonalSite.Domain;

namespace PersonalSite.Application;

public static class TextHelpers
{
    private static readonly MarkdownPipeline PlainPipeline =
        new MarkdownPipelineBuilder().UseAdvancedExtensions().Build();

    /// <summary>Markdown -> plain text. Strips leading '#' markers too (SPEC bug 3).</summary>
    public static string ToPlainText(string? markdown, int max = 0)
    {
        if (string.IsNullOrWhiteSpace(markdown)) return string.Empty;
        var plain = Markdown.ToPlainText(markdown, PlainPipeline);
        plain = Regex.Replace(plain, @"\s+", " ").Trim();
        plain = Regex.Replace(plain, @"^#{1,6}\s*", "");
        return max > 0 && plain.Length > max ? plain[..Math.Max(0, max - 1)].TrimEnd() + "…" : plain;
    }

    public static string CleanTitle(string? title) =>
        Regex.Replace((title ?? string.Empty).Trim(), @"^#{1,6}\s*", "");

    public static string Excerpt(BlogPostListItem p) =>
        !string.IsNullOrWhiteSpace(p.Summary) ? ToPlainText(p.Summary, 220) : string.Empty;

    /// <summary>Skill text may carry an explicit layer: "C#|ui". Plain names keep the guess.</summary>
    public static (string Name, string? Kind) SplitSkill(string? skill)
    {
        var raw = (skill ?? string.Empty).Trim();
        var bar = raw.LastIndexOf('|');
        if (bar > 0)
        {
            var kind = raw[(bar + 1)..].Trim().ToLowerInvariant();
            if (kind is "ui" or "web" or "data") return (raw[..bar].Trim(), kind);
        }
        return (raw, null);
    }

    public static string SkillName(string? skill) => SplitSkill(skill).Name;

    public static string JoinSkill(string name, string? kind) =>
        string.IsNullOrWhiteSpace(kind) ? name.Trim() : $"{name.Trim()}|{kind}";

    public static string LayerLabel(string kind) => kind switch
    {
        "ui" => "زبان",
        "data" => "داده",
        _ => "وب"
    };

    public static (string Label, string Kind) LayerFor(string skill)
    {
        var (name, explicitKind) = SplitSkill(skill);
        if (explicitKind is not null) return (LayerLabel(explicitKind), explicitKind);
        return name.ToLowerInvariant() switch
        {
            "c#" or "fsharp" or "f#" or "vb.net" or "razor" or "blazor" => ("زبان", "ui"),
            "asp.net core" or "asp.net" or ".net" or "dotnet" or "html" or "css" or "javascript" or "typescript" or "react" or "vue" => ("وب", "web"),
            "ef core" or "entity framework" or "postgresql" or "postgres" or "sqlite" or "sql server" or "mysql" or "redis" or "mongodb" => ("داده", "data"),
            _ => ("وب", "web")
        };
    }

    public static List<DiagramNode> ParseDiagram(string? json)
    {
        if (string.IsNullOrWhiteSpace(json) || json.Trim() == "[]") return [];
        try
        {
            var nodes = JsonSerializer.Deserialize<List<DiagramNode>>(json);
            return nodes is null ? [] : nodes.Where(n => !string.IsNullOrWhiteSpace(n.Label)).Take(4).ToList();
        }
        catch { return []; }
    }

    public static List<DiagramNode> InferDiagram(Project project)
    {
        var list = ParseDiagram(project.DiagramNodes);
        if (list.Count >= 2) return list;
        // Honest inference from the tech stack only — no invented nodes beyond listed tech.
        var tech = project.TechStack ?? [];
        if (tech.Count == 0) return [];
        var nodes = new List<DiagramNode>();
        foreach (var t in tech.Take(3))
        {
            var (_, kind) = LayerFor(t);
            nodes.Add(new DiagramNode(t, kind));
        }
        return nodes.Count >= 2 ? nodes : [];
    }

    public static List<DecisionRow> ParseDecisions(string? json)
    {
        if (string.IsNullOrWhiteSpace(json) || json.Trim() == "[]") return [];
        try { return JsonSerializer.Deserialize<List<DecisionRow>>(json) ?? []; }
        catch { return []; }
    }

    public static string NormalizeSearch(string? s)
    {
        if (string.IsNullOrEmpty(s)) return string.Empty;
        var t = s.Replace("ي", "ی").Replace("ك", "ک").Replace("\u200C", " ").Replace("\u200D", "");
        var fa = "۰۱۲۳۴۵۶۷۸۹";
        var ar = "٠١٢٣٤٥٦٧٨٩";
        var chars = t.Select(c =>
        {
            var i = fa.IndexOf(c);
            if (i >= 0) return (char)('0' + i);
            var j = ar.IndexOf(c);
            if (j >= 0) return (char)('0' + j);
            return c;
        }).ToArray();
        return Regex.Replace(new string(chars).ToLowerInvariant(), @"\s+", " ").Trim();
    }

    public static int PersianYear(DateTime utc)
    {
        try
        {
            if (utc.Year < 1000) return 0;
            var tz = TimeZoneInfo.TryFindSystemTimeZoneById("Iran Standard Time", out var iran)
                ? iran
                : TimeZoneInfo.FindSystemTimeZoneById("Asia/Tehran");
            var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), tz);
            return new System.Globalization.PersianCalendar().GetYear(local);
        }
        catch { return utc.Year; }
    }
}
