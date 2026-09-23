using LandingBuilder.Core.Services;

namespace LandingBuilder.Tests.Core;

public class RateLimiterTests
{
    [Fact]
    public async Task ShouldAllowAllRequests_WhenUnderLimit()
    {
        var limiter = new RateLimiter();

        for (var i = 0; i < 3; i++)
            (await limiter.AllowAsync("k", 3, TimeSpan.FromMinutes(1))).Should().BeTrue();
    }

    [Fact]
    public async Task ShouldDenyRequest_WhenLimitExceeded()
    {
        var limiter = new RateLimiter();

        for (var i = 0; i < 3; i++)
            await limiter.AllowAsync("k", 3, TimeSpan.FromMinutes(1));

        (await limiter.AllowAsync("k", 3, TimeSpan.FromMinutes(1))).Should().BeFalse();
    }

    [Fact]
    public async Task ShouldTrackKeysIndependently_WhenDifferentKeysUsed()
    {
        var limiter = new RateLimiter();

        await limiter.AllowAsync("a", 1, TimeSpan.FromMinutes(1));

        (await limiter.AllowAsync("b", 1, TimeSpan.FromMinutes(1))).Should().BeTrue();
    }

    [Fact]
    public async Task ShouldAllowAgain_WhenWindowExpired()
    {
        var limiter = new RateLimiter();
        var window = TimeSpan.FromMilliseconds(100);

        (await limiter.AllowAsync("k", 1, window)).Should().BeTrue();
        (await limiter.AllowAsync("k", 1, window)).Should().BeFalse();

        await Task.Delay(300);

        (await limiter.AllowAsync("k", 1, window)).Should().BeTrue();
    }

    [Fact]
    public async Task ShouldRemoveIdleBuckets_WhenCleanupRuns()
    {
        var limiter = new RateLimiter();
        await limiter.AllowAsync("k", 1, TimeSpan.FromMinutes(10));
        (await limiter.AllowAsync("k", 1, TimeSpan.FromMinutes(10))).Should().BeFalse();

        await limiter.CleanupAsync(TimeSpan.Zero);

        (await limiter.AllowAsync("k", 1, TimeSpan.FromMinutes(10))).Should().BeTrue();
    }

    [Fact]
    public async Task ShouldRespectLimit_WhenRequestsAreConcurrent()
    {
        var limiter = new RateLimiter();

        var results = await Task.WhenAll(
            Enumerable.Range(0, 20).Select(_ => limiter.AllowAsync("k", 5, TimeSpan.FromMinutes(1))));

        results.Count(r => r).Should().Be(5);
    }

    [Fact]
    public async Task ShouldKeepActiveBuckets_WhenCleanupRuns()
    {
        var limiter = new RateLimiter();
        await limiter.AllowAsync("k", 1, TimeSpan.FromMinutes(10));

        await limiter.CleanupAsync(TimeSpan.FromMinutes(30));

        (await limiter.AllowAsync("k", 1, TimeSpan.FromMinutes(10))).Should().BeFalse();
    }
}