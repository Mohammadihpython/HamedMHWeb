using System.Buffers;
using System.Collections.Concurrent;
using System.Security.Cryptography;

namespace PersonalSite.Application;

public record InitUploadRequest(string FileName, long TotalSizeBytes, int ChunkSizeBytes);

public class UploadSession
{
    public required string Id { get; init; }
    public required string FilePath { get; init; }
    public required string OriginalFileName { get; init; }
    public required long TotalSizeBytes { get; init; }
    public required int ChunkSizeBytes { get; init; }
    public required int TotalChunks { get; init; }
    public bool[] ReceivedChunks { get; init; } = default!;
    public readonly object Lock = new();
}

public class UploadSessionStore
{
    private readonly ConcurrentDictionary<string, UploadSession> _s = new();
    public void Add(UploadSession s) => _s[s.Id] = s;
    public bool TryGet(string id, out UploadSession session) => _s.TryGetValue(id, out session!);
}
