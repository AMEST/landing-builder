using System.Collections.Concurrent;

namespace LandingBuilder.Core.Services;

public class RateLimiter
{
    private readonly ConcurrentDictionary<string, Queue<DateTime>> _log = new();

    public bool Allow(string key, int maxRequests, TimeSpan window)
    {
        var now = DateTime.UtcNow;
        var queue = _log.GetOrAdd(key, _ => new Queue<DateTime>());

        lock (queue)
        {
            while (queue.Count > 0 && now - queue.Peek() > window)
                queue.Dequeue();

            if (queue.Count >= maxRequests)
                return false;

            queue.Enqueue(now);
            return true;
        }
    }

    public void Cleanup(TimeSpan olderThan)
    {
        foreach (var (key, queue) in _log)
        {
            lock (queue)
            {
                while (queue.TryPeek(out var first) && DateTime.UtcNow - first > olderThan)
                    queue.Dequeue();
                if (queue.Count == 0)
                    _log.TryRemove(key, out _);
            }
        }
    }
}