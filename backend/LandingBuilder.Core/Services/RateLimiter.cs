using System.Collections.Concurrent;

namespace LandingBuilder.Core.Services;

public class RateLimiter
{
    private readonly ConcurrentDictionary<string, Bucket> _log = new();

    public async Task<bool> AllowAsync(string key, int maxRequests, TimeSpan window)
    {
        while (true)
        {
            var bucket = _log.GetOrAdd(key, _ => new Bucket());
            await bucket.Gate.WaitAsync();
            try
            {
                // Cleanup can retire the bucket while this request is waiting for its gate.
                if (!_log.TryGetValue(key, out var current) || !ReferenceEquals(current, bucket)) continue;
                var now = DateTime.UtcNow;
                while (bucket.Entries.Count > 0 && now - bucket.Entries.Peek() > window)
                    bucket.Entries.Dequeue();

                if (bucket.Entries.Count >= maxRequests)
                    return false;

                bucket.Entries.Enqueue(now);
                return true;
            }
            finally
            {
                bucket.Gate.Release();
            }
        }
    }

    public async Task CleanupAsync(TimeSpan olderThan)
    {
        var cutoff = DateTime.UtcNow - olderThan;
        foreach (var (key, bucket) in _log)
        {
            await bucket.Gate.WaitAsync();
            try
            {
                while (bucket.Entries.TryPeek(out var first) && first < cutoff)
                    bucket.Entries.Dequeue();
                if (bucket.Entries.Count == 0)
                    _log.TryRemove(new KeyValuePair<string, Bucket>(key, bucket));
            }
            finally
            {
                bucket.Gate.Release();
            }
        }
    }

    private sealed class Bucket
    {
        public Queue<DateTime> Entries { get; } = new();
        public SemaphoreSlim Gate { get; } = new(1, 1);
    }
}
