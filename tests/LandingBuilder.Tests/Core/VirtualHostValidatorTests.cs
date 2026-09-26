using LandingBuilder.Core.Services;

namespace LandingBuilder.Tests.Core;

public class VirtualHostValidatorTests
{
    [Theory]
    [InlineData("example.com", "example.com")]
    [InlineData("Example.COM", "example.com")]
    [InlineData("  example.com  ", "example.com")]
    [InlineData("example.com.", "example.com")]
    [InlineData("Example.COM.", "example.com")]
    [InlineData("example.com:8080", "example.com")]
    [InlineData("https://example.com/page", "example.com")]
    [InlineData("http://example.com", "example.com")]
    [InlineData("sub.shop.example.com", "sub.shop.example.com")]
    [InlineData("www.example.com", "www.example.com")]
    [InlineData("localhost", "localhost")]
    [InlineData("[::1]:8080", "[::1]")]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData(null, null)]
    public void ShouldNormalize_WhenGivenRawInput(string? input, string? expected)
    {
        VirtualHostValidator.Normalize(input).Should().Be(expected);
    }

    [Theory]
    [InlineData("example.com")]
    [InlineData("sub.example.com")]
    [InlineData("my-site.io")]
    [InlineData("localhost")]
    [InlineData("a-b.com")]
    public void ShouldBeValid_WhenHostnameIsWellFormed(string domain)
    {
        VirtualHostValidator.IsValid(domain).Should().BeTrue();
    }

    [Theory]
    [InlineData("127.0.0.1")]
    [InlineData("10.0.0.1")]
    [InlineData("192.168.1.1")]
    [InlineData("[::1]")]
    [InlineData("[2001:db8::1]")]
    [InlineData("http://example.com")]
    [InlineData("https://example.com/page")]
    [InlineData("example.com:8080")]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData(null)]
    [InlineData("bad_domain")]
    [InlineData("-bad.com")]
    [InlineData("bad-.com")]
    [InlineData("has space.com")]
    [InlineData(".example.com")]
    [InlineData("exa mple.com")]
    public void ShouldReject_WhenDomainIsNotValidHostname(string? domain)
    {
        VirtualHostValidator.IsValid(domain).Should().BeFalse();
    }

    [Fact]
    public void ShouldReject_WhenDomainExceedsMaxLength()
    {
        var label63 = new string('a', 63);
        var valid253 = $"{label63}.{label63}.{label63}.{new string('a', 61)}";
        valid253.Length.Should().Be(253);

        VirtualHostValidator.IsValid(valid253).Should().BeTrue();
        VirtualHostValidator.IsValid($"{valid253}a").Should().BeFalse();
    }

    [Fact]
    public void ShouldReject_WhenSingleLabelExceedsMaxLength()
    {
        VirtualHostValidator.IsValid(new string('a', 64)).Should().BeFalse();
    }

    [Fact]
    public void ShouldNormalizeIpv6Literal_WhenPortPresent()
    {
        VirtualHostValidator.Normalize("[2001:db8::1]:8080").Should().Be("[2001:db8::1]");
    }

    [Fact]
    public void ShouldTreatWwwAsDistinct_FromApex()
    {
        VirtualHostValidator.IsValid("www.example.com").Should().BeTrue();
        VirtualHostValidator.Normalize("www.example.com").Should().Be("www.example.com");
        VirtualHostValidator.Normalize("www.example.com").Should().NotBe(VirtualHostValidator.Normalize("example.com"));
    }
}