using System.Collections.Concurrent;
using System.Diagnostics;

namespace PersonalSite.Infrastructure.Services;

/// <summary>
/// Real request spans for the home-page trace panel (SPEC §6).
/// Allow-list only: names/kinds/timings + Persian explanation. Never SQL,
/// parameters, paths, IPs or headers. Last 200 traces, 5-minute expiry.
/// </summary>
public sealed class RequestTraceStore
{
    public static readonly ActivitySource Source = new("PersonalSite.Requests", "1.0.0");
    private readonly ConcurrentDictionary<string, (DateTime Expires, TraceData Data)> _store = new();
    private readonly ActivityListener _listener;
    private volatile int _count;
    private readonly object _pendingLock = new();
    private readonly ConcurrentDictionary<string, List<SpanData>> _pending = new();

    public RequestTraceStore()
    {
        _listener = new ActivityListener
        {
            ShouldListenTo = s => s.Name == "PersonalSite.Requests"
                || s.Name == "Microsoft.EntityFrameworkCore.Database.Command",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStarted = _ => { },
            ActivityStopped = OnStopped
        };
        ActivitySource.AddActivityListener(_listener);
    }

    public sealed record SpanData(string Name, string Kind, double StartMs, double DurationMs, string Explanation);
    public sealed record TraceData(string Status, double TotalMs, List<SpanData> Spans);

    private void OnStopped(Activity activity)
    {
        // Only keep the root request activity (and its sampled children are
        // kept via the root's own start/duration; EF activities created by
        // the DbContext's own source are recorded when they stop under us).
        if (activity.OperationName != "http.request")
        {
            // EF child: attach to parent trace if root already known, else buffer by trace id.
            try
            {
                var (name, kind, expl) = Classify(activity);
                var tid = activity.TraceId.ToString();
                lock (_pendingLock)
                {
                    if (!_pending.TryGetValue(tid, out var list)) { list = []; _pending[tid] = list; }
                    list.Add(new SpanData(name, kind, 0, Math.Max(0.1, activity.Duration.TotalMilliseconds), expl));
                }
                AttachChild(tid, new SpanData(name, kind, 0, Math.Max(0.1, activity.Duration.TotalMilliseconds), expl));
            }
            catch { }
            return;
        }
        try
        {
            var spans = new List<SpanData>();
            var rootStart = activity.StartTimeUtc;
            EnumerateSpan(activity, rootStart, spans);
            var total = activity.Duration.TotalMilliseconds;
            var id = activity.TraceId.ToString();
            if (_pending.TryRemove(id, out var childSpans))
            {
                foreach (var cs in childSpans) spans.Add(cs with { StartMs = Math.Max(0, total / 2) });
                // NOTE: EF child start offsets are not available after the fact;
                // duration is real, horizontal offset is approximate. Never invent SQL.
            }
            _store[id] = (DateTime.UtcNow.AddMinutes(5), new TraceData("ok", total, spans.OrderBy(s => s.StartMs).Take(40).ToList()));
            _count = _store.Count;
            Prune();
        }
        catch { /* tracing must never break a request */ }
    }

    private static void EnumerateSpan(Activity a, DateTime rootStart, List<SpanData> spans)
    {
        var (name, kind, expl) = Classify(a);
        spans.Add(new SpanData(name, kind,
            Math.Max(0, (a.StartTimeUtc - rootStart).TotalMilliseconds),
            Math.Max(0.1, a.Duration.TotalMilliseconds), expl));
        // Activity has no children list; EF spans arrive as separate stopped
        // activities and are attached by TraceParent listener below via store.
    }

    internal static (string Name, string Kind, string Explanation) Classify(Activity a)
    {
        var op = a.OperationName;
        if (op.Contains("Microsoft.EntityFrameworkCore.Database.Command", StringComparison.OrdinalIgnoreCase)
            || op.Contains("command", StringComparison.OrdinalIgnoreCase))
            return ("خواندن داده از دیتابیس", "data", "یک کوئری از SQLite خوانده شد. متن کوئری نمایش داده نمی‌شود.");
        if (op.Contains("routing", StringComparison.OrdinalIgnoreCase))
            return ("مسیریابی", "web", "آدرس درخواست به صفحهٔ درست وصل شد.");
        if (op.Contains("render", StringComparison.OrdinalIgnoreCase) || op.Contains("razor", StringComparison.OrdinalIgnoreCase))
            return ("رندر صفحه", "ui", "صفحه در سرور ساخته شد.");
        if (op == "http.request")
            return ("دریافت درخواست", "web", "درخواست شما به سرور رسید.");
        return (op, "web", "این مرحله در سرور انجام شد.");
    }

    private void Prune()
    {
        if (_count <= 200 && _store.Count <= 220) return;
        var now = DateTime.UtcNow;
        foreach (var kv in _store)
            if (kv.Value.Expires < now) _store.TryRemove(kv.Key, out _);
        if (_store.Count > 200)
        {
            foreach (var kv in _store.OrderBy(k => k.Value.Expires).Take(_store.Count - 200))
                _store.TryRemove(kv.Key, out _);
        }
        _count = _store.Count;
    }

    public TraceData? Get(string traceId)
    {
        if (string.IsNullOrWhiteSpace(traceId)) return null;
        if (_store.TryGetValue(traceId, out var entry) && entry.Expires >= DateTime.UtcNow)
            return entry.Data;
        return null;
    }

    /// <summary>Attach a finished EF child span to its root trace (called by listener for non-root activities).</summary>
    public void AttachChild(string traceId, SpanData span)
    {
        if (!_store.TryGetValue(traceId, out var entry)) return;
        var spans = entry.Data.Spans;
        if (spans.Count >= 40) return;
        spans.Add(span);
        spans.Sort((x, y) => x.StartMs.CompareTo(y.StartMs));
    }
}
