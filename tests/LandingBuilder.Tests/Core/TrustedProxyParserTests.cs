using System.Net;
using LandingBuilder.Core.Services;

namespace LandingBuilder.Tests.Core;

public class TrustedProxyParserTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ShouldReturnEmptyLists_WhenValueIsBlank(string? value)
    {
        var (proxies, networks) = TrustedProxyParser.Parse(value);

        proxies.Should().BeEmpty();
        networks.Should().BeEmpty();
    }

    [Fact]
    public void ShouldParseSingleIp_WhenEntryIsAddress()
    {
        var (proxies, networks) = TrustedProxyParser.Parse("10.1.2.3");

        proxies.Should().ContainSingle();
        proxies[0].Should().Be(IPAddress.Parse("10.1.2.3"));
        networks.Should().BeEmpty();
    }

    [Fact]
    public void ShouldParseSingleNetwork_WhenEntryIsCidr()
    {
        var (proxies, networks) = TrustedProxyParser.Parse("10.0.0.0/8");

        proxies.Should().BeEmpty();
        networks.Should().ContainSingle();
        networks[0].BaseAddress.Should().Be(IPAddress.Parse("10.0.0.0"));
        networks[0].PrefixLength.Should().Be(8);
    }

    [Fact]
    public void ShouldParseMixedList_WhenEntriesAreCommaSeparated()
    {
        var (proxies, networks) = TrustedProxyParser.Parse("127.0.0.1, 10.0.0.0/8 , 192.168.0.0/16, 2001:db8::1");

        proxies.Should().HaveCount(2);
        proxies.Should().Contain(IPAddress.Parse("127.0.0.1"));
        proxies.Should().Contain(IPAddress.Parse("2001:db8::1"));
        networks.Should().HaveCount(2);
        networks[0].PrefixLength.Should().Be(8);
        networks[1].PrefixLength.Should().Be(16);
    }

    [Fact]
    public void ShouldIgnoreEmptySegments_WhenValueHasTrailingCommas()
    {
        var (proxies, networks) = TrustedProxyParser.Parse("127.0.0.1,,");

        proxies.Should().ContainSingle();
        networks.Should().BeEmpty();
    }

    [Theory]
    [InlineData("999.1.1.1")]
    [InlineData("not-an-ip")]
    [InlineData("10.0.0.0/33")]
    public void ShouldThrow_WhenEntryIsInvalid(string value)
    {
        var act = () => TrustedProxyParser.Parse(value);

        act.Should().Throw<FormatException>();
    }
}
