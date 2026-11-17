using LandingBuilder.Api.Services;
using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;
using LandingBuilder.Core.Services;
using LandingBuilder.Shared.DTOs;

namespace LandingBuilder.Tests.Api.Services;

public class VirtualHostsAppServiceTests
{
    private const string Domain = "example.com";

    private readonly IVirtualHostRepository _hosts = A.Fake<IVirtualHostRepository>();
    private readonly IPageRepository _pages = A.Fake<IPageRepository>();
    private readonly VirtualHostsAppService _sut;

    public VirtualHostsAppServiceTests()
    {
        _sut = new VirtualHostsAppService(_hosts, _pages, TestLanguage.EnglishPreferred(), A.Fake<IUserAccessAppService>());
        A.CallTo(() => _hosts.DomainExistsAsync(A<string>._)).Returns(false);
    }

    private static VirtualHost Host(string domain = Domain, string id = "vh1") => new()
    {
        Id = id,
        Domain = domain,
        CreatedAt = DateTime.UtcNow
    };

    private static async Task<DomainValidationException> ThrowAsync(Func<Task> act) =>
        await Assert.ThrowsAsync<DomainValidationException>(act);

    [Theory]
    [InlineData("http://example.com")]
    [InlineData("https://example.com/path")]
    [InlineData("example.com:8080")]
    [InlineData("127.0.0.1")]
    [InlineData("10.0.0.1")]
    [InlineData("[::1]")]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("bad_domain")]
    public async Task ShouldRejectInvalidDomain_WhenDomainIsMalformed(string domain)
    {
        var ex = await ThrowAsync(() => _sut.CreateAsync("user", new CreateVirtualHostRequest(domain)));

        ex.Code.Should().Be("invalid_domain");
    }

    [Fact]
    public async Task ShouldNormalizeDomain_WhenCreating()
    {
        VirtualHost? created = null;
        A.CallTo(() => _hosts.CreateAsync(A<VirtualHost>._)).Invokes((VirtualHost h) => created = h).Returns(Host());

        var result = await _sut.CreateAsync("user", new CreateVirtualHostRequest("ExamPle.COM."));

        created!.Domain.Should().Be(Domain);
        result.Domain.Should().Be(Domain);
    }

    [Fact]
    public async Task ShouldAllowWwwAndApex_AsDistinctDomains()
    {
        A.CallTo(() => _hosts.CreateAsync(A<VirtualHost>._)).ReturnsNextFromSequence(Host("example.com"), Host("www.example.com"));

        var apex = await _sut.CreateAsync("user", new CreateVirtualHostRequest("example.com"));
        var www = await _sut.CreateAsync("user", new CreateVirtualHostRequest("www.example.com"));

        apex.Domain.Should().Be("example.com");
        www.Domain.Should().Be("www.example.com");
        A.CallTo(() => _hosts.DomainExistsAsync("example.com")).MustHaveHappenedOnceExactly();
        A.CallTo(() => _hosts.DomainExistsAsync("www.example.com")).MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task ShouldThrow_WhenDomainAlreadyExists()
    {
        A.CallTo(() => _hosts.DomainExistsAsync(Domain)).Returns(true);

        var ex = await ThrowAsync(() => _sut.CreateAsync("user", new CreateVirtualHostRequest(Domain)));

        ex.Code.Should().Be("domain_exists");
        ex.StatusCode.Should().Be(409);
    }

    [Fact]
    public async Task ShouldReturnHostsWithPagesCounts_WhenListing()
    {
        A.CallTo(() => _hosts.GetAllAsync()).Returns(new List<VirtualHost> { Host("example.com", "vh1"), Host("shop.com", "vh2") });
        A.CallTo(() => _pages.GetAllAsync()).Returns(new List<Page>
        {
            new() { Id = "p1", Slug = "a", Domain = "example.com" },
            new() { Id = "p2", Slug = "b", Domain = "example.com" },
            new() { Id = "p3", Slug = "c", Domain = null }
        });

        var result = await _sut.ListAsync("user");

        result.Should().HaveCount(2);
        result.Single(h => h.Domain == "example.com").PagesCount.Should().Be(2);
        result.Single(h => h.Domain == "shop.com").PagesCount.Should().Be(0);
    }

    [Fact]
    public async Task ShouldReturnNull_WhenHostDoesNotExist()
    {
        A.CallTo(() => _hosts.GetByIdAsync("missing")).Returns((VirtualHost?)null);

        (await _sut.GetAsync("user", "missing")).Should().BeNull();
    }

    [Fact]
    public async Task ShouldReturnDtoWithPagesCount_WhenHostExists()
    {
        A.CallTo(() => _hosts.GetByIdAsync("vh1")).Returns(Host());
        A.CallTo(() => _hosts.CountBoundPagesAsync(Domain)).Returns(3);

        var result = await _sut.GetAsync("user", "vh1");

        result!.Domain.Should().Be(Domain);
        result.PagesCount.Should().Be(3);
    }

    [Fact]
    public async Task ShouldReturnFalse_WhenDeletingMissingHost()
    {
        A.CallTo(() => _hosts.GetByIdAsync("missing")).Returns((VirtualHost?)null);

        (await _sut.DeleteAsync("user", "missing")).Should().BeFalse();
    }

    [Fact]
    public async Task ShouldThrow_WhenDeletingHostWithBoundPages()
    {
        A.CallTo(() => _hosts.GetByIdAsync("vh1")).Returns(Host());
        A.CallTo(() => _hosts.CountBoundPagesAsync(Domain)).Returns(2);

        var ex = await ThrowAsync(() => _sut.DeleteAsync("user", "vh1"));

        ex.Code.Should().Be("virtual_host_in_use");
        ex.StatusCode.Should().Be(409);
    }

    [Fact]
    public async Task ShouldDelete_WhenNoPagesBound()
    {
        A.CallTo(() => _hosts.GetByIdAsync("vh1")).Returns(Host());
        A.CallTo(() => _hosts.CountBoundPagesAsync(Domain)).Returns(0);
        A.CallTo(() => _hosts.DeleteAsync("vh1")).Returns(true);

        (await _sut.DeleteAsync("user", "vh1")).Should().BeTrue();
        A.CallTo(() => _hosts.DeleteAsync("vh1")).MustHaveHappenedOnceExactly();
    }

    [Theory]
    [InlineData("ru-RU, en-US;q=0.8", "Домен должен быть валидным hostname без схемы, порта, пути и IP-адреса")]
    [InlineData("en-US, ru-RU;q=0.8", "Domain must be a valid hostname without a scheme, port, path, or IP address")]
    public async Task ShouldLocalizeError_WhenDomainIsInvalid(string acceptLanguage, string expectedMessage)
    {
        var sut = new VirtualHostsAppService(_hosts, _pages, TestLanguage.For(acceptLanguage), A.Fake<IUserAccessAppService>());

        var ex = await ThrowAsync(() => sut.CreateAsync("user", new CreateVirtualHostRequest("https://example.com")));

        ex.Code.Should().Be("invalid_domain");
        ex.Message.Should().Be(expectedMessage);
    }
}
