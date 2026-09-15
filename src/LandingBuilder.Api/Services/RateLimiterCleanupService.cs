using LandingBuilder.Core.Services;

namespace LandingBuilder.Api.Services;

public class RateLimiterCleanupService : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan IdleThreshold = TimeSpan.FromMinutes(30);

    private readonly RateLimiter _rateLimiter;

    public RateLimiterCleanupService(RateLimiter rateLimiter)
    {
        _rateLimiter = rateLimiter;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            // IdleThreshold >= максимального окна RateLimiter (15 мин для login) +
            // запас, чтобы чистка не «обнуляла» ещё-активные окна.
            await _rateLimiter.CleanupAsync(IdleThreshold);
        }
    }
}