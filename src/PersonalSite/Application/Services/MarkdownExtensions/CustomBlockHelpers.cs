namespace PersonalSite.Application.Services.MarkdownExtensions;

/// <summary>Shared helpers for the fenced custom blocks (```callout, ```spoiler, …).</summary>
public static class CustomBlockHelpers
{
    /// <summary>
    /// Counts backticks at <paramref name="offset"/>; returns the count when it is
    /// a fence (3 or more), otherwise 0.
    /// </summary>
    public static int MatchTripleBacktick(string text, int offset)
    {
        if (offset < 0 || offset >= text.Length || text[offset] != '`') return 0;
        int start = offset;
        while (offset < text.Length && text[offset] == '`') offset++;
        int count = offset - start;
        return count >= 3 ? count : 0;
    }
}
