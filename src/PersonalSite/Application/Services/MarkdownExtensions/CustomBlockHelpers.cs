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
        // Callers pass processor.Start (absolute document offset) together with
        // slice.ToString() (which starts at slice.Start), so index relative to
        // the first backtick found at/after the indent instead of trusting offset.
        int i = 0;
        while (i < text.Length && (text[i] == ' ' || text[i] == '\t')) i++;
        if (i >= text.Length || text[i] != '`') return 0;
        int start = i;
        while (i < text.Length && text[i] == '`') i++;
        int count = i - start;
        return count >= 3 ? count : 0;
    }
}
