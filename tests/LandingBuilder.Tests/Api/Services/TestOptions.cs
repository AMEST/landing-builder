using Microsoft.Extensions.Options;

namespace LandingBuilder.Tests.Api.Services;

internal static class TestOptions
{
    public static IOptions<T> Create<T>(T value) where T : class => Options.Create(value);
}