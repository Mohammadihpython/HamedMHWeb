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
            // EF Core 10 does not create ActivitySource spans for every provider,
            // so database timings are recorded by TraceDbInterceptor instead.
            ShouldListenTo = s => s.Name == "PersonalSite.Requests",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            SampleUsingParentId = (ref ActivityCreationOptions<string> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStarted = _ => { },
            ActivityStopped = OnStopped
        };
        ActivitySource.AddActivityListener(_listener);
    }

    public sealed record SpanData(string Name, string Kind, double StartMs, double DurationMs, string Explanation);
    public sealed record TraceData(string Status, double TotalMs, List<SpanData> Spans);

    /// <summary>Offset of a child activity from the start of its root request.</summary>
    private static double OffsetFromRoot(Activity activity, Activity? root)
    {
        var start = root?.StartTimeUtc ?? activity.Parent?.StartTimeUtc;
        if (start is null) return 0;
        return Math.Max(0, (activity.StartTimeUtc - start.Value).TotalMilliseconds);
    }

    private void OnStopped(Activity activity)
    {
        try
        {
            if (activity.OperationName == "http.request")
            {
                var spans = new List<SpanData>();
                EnumerateSpan(activity, activity.StartTimeUtc, spans);
                var total = activity.Duration.TotalMilliseconds;
                var id = activity.TraceId.ToString();
                if (_pending.TryRemove(id, out var childSpans))
                {
                    // Child start offsets were measured when the child ran, so
                    // they are real (not guesses).
                    foreach (var cs in childSpans) spans.Add(cs);
                }
                if (_dbTotals.TryRemove(id, out var db))
                    spans.Add(DbSpan(db));
                _store[id] = (DateTime.UtcNow.AddMinutes(5),
                    new TraceData("ok", total, spans.OrderBy(s => s.StartMs).Take(40).ToList()));
                _count = _store.Count;
                Prune();
                return;
            }

            // Child span of a request we traced: keep the real start offset.
            var startMs = OffsetFromRoot(activity, activity.Parent);
            var (name, kind, expl) = Classify(activity);
            RecordChild(activity.TraceId.ToString(), new SpanData(
                name, kind, startMs, Math.Max(0.1, activity.Duration.TotalMilliseconds), expl));
        }
        catch { /* tracing must never break a request */ }
    }

    private static void EnumerateSpan(Activity a, DateTime rootStart, List<SpanData> spans)
    {
        var (name, kind, expl) = Classify(a);
        spans.Add(new SpanData(name, kind,
            Math.Max(0, (a.StartTimeUtc - rootStart).TotalMilliseconds),
            Math.Max(0.1, a.Duration.TotalMilliseconds), expl));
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

    /// <summary>Record a finished child span for the current request trace.</summary>
    public void RecordChild(string? traceId, SpanData? span)
    {
        if (span is null || string.IsNullOrEmpty(traceId)) return;
        lock (_pendingLock)
        {
            // Already-finished trace (for example the Blazor circuit after a
            // prerender): append directly.
            if (_store.TryGetValue(traceId, out var entry))
            {
                AddToTrace(entry.Data, span);
                return;
            }
            if (!_pending.TryGetValue(traceId, out var list)) { list = []; _pending[traceId] = list; }
            if (list.Count < 40) list.Add(span);
        }
    }

    private static void AddToTrace(TraceData data, SpanData span)
    {
        if (data.Spans.Count >= 40) return;
        data.Spans.Add(span);
        data.Spans.Sort((x, y) => x.StartMs.CompareTo(y.StartMs));
    }

    // Sum of all database commands per trace: the panel shows one row per layer.
    private readonly ConcurrentDictionary<string, (double StartMs, double TotalMs, int Count)> _dbTotals = new();

    private static SpanData DbSpan((double StartMs, double TotalMs, int Count) t) => new(
        t.Count > 1 ? $"خواندن داده از دیتابیس ({t.Count} کوئری)" : "خواندن داده از دیتابیس",
        "data", t.StartMs, Math.Max(0.1, t.TotalMs),
        "کوئری‌های SQLite خوانده شد. متن کوئری نمایش داده نمی‌شود.");

    /// <summary>Database command finished: add its real duration to the one data-layer row.</summary>
    public void RecordDatabase(double durationMs, string? traceId = null)
    {
        var activity = Activity.Current;
        traceId ??= activity?.TraceId.ToString();
        if (string.IsNullOrEmpty(traceId)) return;

        var duration = Math.Max(0.1, durationMs);
        var startMs = activity?.Parent is { } parent
            ? Math.Max(0, (DateTime.UtcNow - parent.StartTimeUtc).TotalMilliseconds - durationMs)
            : 0;

        var total = _dbTotals.AddOrUpdate(traceId,
            _ => (startMs, duration, 1),
            (_, old) => (Math.Min(old.StartMs, startMs), old.TotalMs + duration, old.Count + 1));

        // Trace already stored (for example a later Blazor circuit call):
        // replace the aggregate row in place.
        if (_store.TryGetValue(traceId, out var entry))
        {
            lock (_pendingLock)
            {
                var span = DbSpan(total);
                var idx = entry.Data.Spans.FindIndex(s => s.Name.StartsWith("خواندن داده از دیتابیس", StringComparison.Ordinal));
                if (idx >= 0) entry.Data.Spans[idx] = span;
                else entry.Data.Spans.Add(span);
                entry.Data.Spans.Sort((x, y) => x.StartMs.CompareTo(y.StartMs));
            }
        }
    }
}
