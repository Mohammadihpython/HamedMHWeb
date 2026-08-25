using System.Threading.Channels;
using PersonalSite.Domain;

namespace PersonalSite.Infrastructure;

/// <summary>
/// In-process, thread-safe queue decoupling visit recording from requests.
/// A BackgroundService drains it in batches so a visit never blocks a request
/// and SQLite never takes a write per page load.
/// </summary>
public class VisitQueue : IVisitQueue
{
    private readonly Channel<SiteVisit> _channel = Channel.CreateBounded<SiteVisit>(
        new BoundedChannelOptions(20_000)
        {
            SingleReader = true,
            FullMode = BoundedChannelFullMode.DropOldest
        });

    public bool TryEnqueue(SiteVisit visit) => _channel.Writer.TryWrite(visit);

    /// <summary>Approximate number of queued visits awaiting persistence.</summary>
    public int Count => _channel.Reader.Count;

    internal ChannelReader<SiteVisit> Reader => _channel.Reader;
}

public interface IVisitQueue
{
    bool TryEnqueue(SiteVisit visit);
}

/// <summary>
/// Add-once store used for one-like-per-visitor dedup.
/// Purely in-memory — appropriate for a single-instance personal site.
/// </summary>
public class InMemoryOnceStore : IOnceStore
{
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, HashSet<string>> _sets = new();

    public Task<bool> AddOnceAsync(string key, string member, CancellationToken ct = default)
    {
        var set = _sets.GetOrAdd(key, _ => new HashSet<string>());
        lock (set)
        {
            return Task.FromResult(set.Add(member));
        }
    }
}

public interface IOnceStore
{
    /// <returns>true if newly added; false when the member already existed.</returns>
    Task<bool> AddOnceAsync(string key, string member, CancellationToken ct = default);
}
