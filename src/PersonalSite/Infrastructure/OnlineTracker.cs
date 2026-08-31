using System.Collections.Concurrent;

namespace PersonalSite.Infrastructure;

/// <summary>
/// Lightweight, real-time IP last-seen tracker for accurate "online now" counts.
/// Independent of the DB visit dedup — updates on every request regardless of
/// whether the visit was enqueued or deduplicated.
/// </summary>
public class OnlineTracker
{
    private const int OnlineWindowSeconds = 300; // 5 minutes
    private readonly ConcurrentDictionary<string, DateTime> _lastSeen = new();

    public void Track(string ipHash)
    {
        if (!string.IsNullOrEmpty(ipHash))
            _lastSeen[ipHash] = DateTime.UtcNow;
    }

    public int GetOnlineCount()
    {
        var cutoff = DateTime.UtcNow.AddSeconds(-OnlineWindowSeconds);
        var count = 0;
        foreach (var kv in _lastSeen)
        {
            if (kv.Value >= cutoff)
                count++;
            else
                _lastSeen.TryRemove(kv.Key, out _);
        }
        return count;
    }

    public void Seed(IEnumerable<string> ipHashes)
    {
        var now = DateTime.UtcNow;
        foreach (var ip in ipHashes)
        {
            if (!string.IsNullOrEmpty(ip))
                _lastSeen.TryAdd(ip, now);
        }
    }
}
