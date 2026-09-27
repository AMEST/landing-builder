using AwesomeAssertions;
using LandingBuilder.Api.Spa;
using Xunit;

namespace LandingBuilder.Tests.Api.Spa;

public class SpaFallbackExtensionsTests
{
    [Theory]
    [InlineData("https", "example.com", "/api/media/abc123", "https://example.com/api/media/abc123")]
    [InlineData("https", "example.com:8080", "/api/media/abc123", "https://example.com:8080/api/media/abc123")]
    [InlineData("http", "example.com", "/media/abc123", "http://example.com/media/abc123")]
    public void ShouldResolveAbsoluteUrl_ForRootRelativePath(string scheme, string host, string url, string expected)
    {
        SpaFallbackExtensions.ResolveAbsoluteUrl(scheme, host, url).Should().Be(expected);
    }

    [Theory]
    [InlineData("https://cdn.example.com/og.png")]
    [InlineData("http://cdn.example.com/og.png")]
    public void ShouldKeepUrlAsIs_WhenAlreadyAbsolute(string url)
    {
        SpaFallbackExtensions.ResolveAbsoluteUrl("https", "example.com", url).Should().Be(url);
    }

    [Fact]
    public void ShouldResolveProtocolRelativeUrl_WithRequestScheme()
    {
        SpaFallbackExtensions.ResolveAbsoluteUrl("http", "example.com", "//cdn.example.com/og.png")
            .Should().Be("http://cdn.example.com/og.png");
    }

    [Fact]
    public void ShouldResolveBareRelativeUrl_AgainstRequestHost()
    {
        SpaFallbackExtensions.ResolveAbsoluteUrl("https", "example.com", "images/og.png")
            .Should().Be("https://example.com/images/og.png");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ShouldReturnNull_WhenUrlNullOrBlank(string? url)
    {
        SpaFallbackExtensions.ResolveAbsoluteUrl("https", "example.com", url).Should().BeNull();
    }
}