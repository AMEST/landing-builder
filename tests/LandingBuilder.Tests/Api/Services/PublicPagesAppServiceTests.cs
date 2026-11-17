using LandingBuilder.Api.Services;
using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;

namespace LandingBuilder.Tests.Api.Services;

public class PublicPagesAppServiceTests
{
    private const string DefaultHost = "localhost";

    private readonly IPageRepository _pages = A.Fake<IPageRepository>();
    private readonly IVirtualHostRepository _hosts = A.Fake<IVirtualHostRepository>();
    private readonly PublicPagesAppService _sut;

    public PublicPagesAppServiceTests()
    {
        _sut = new PublicPagesAppService(_pages, _hosts, A.Fake<IUserAccessAppService>());
        A.CallTo(() => _hosts.GetByDomainAsync(A<string>._)).Returns((VirtualHost?)null);
        A.CallTo(() => _hosts.GetByDomainAsync("example.com")).Returns(new VirtualHost { Id = "vh1", Domain = "example.com" });
        A.CallTo(() => _hosts.GetByDomainAsync("shop.example.com")).Returns(new VirtualHost { Id = "vh2", Domain = "shop.example.com" });
    }

    private static Page Page(string slug = "home", string status = "published", string? domain = null) => new()
    {
        Id = "p1",
        Slug = slug,
        Domain = domain,
        Title = "Home",
        Status = status,
        Root = new BlockNode { Id = "root", Type = "section" }
    };

    [Fact]
    public async Task ShouldReturnNull_WhenHomePageDoesNotExist()
    {
        A.CallTo(() => _pages.GetHomeAsync(null)).Returns((Page?)null);

        (await _sut.GetHomeAsync(DefaultHost)).Should().BeNull();
    }

    [Fact]
    public async Task ShouldReturnNull_WhenHomePageIsNotPublished()
    {
        A.CallTo(() => _pages.GetHomeAsync(null)).Returns(Page("home", "draft"));

        (await _sut.GetHomeAsync(DefaultHost)).Should().BeNull();
    }

    [Fact]
    public async Task ShouldReturnDto_WhenHomePageIsPublished()
    {
        A.CallTo(() => _pages.GetHomeAsync(null)).Returns(Page());

        var result = await _sut.GetHomeAsync(DefaultHost);

        result!.Id.Should().Be("p1");
    }

    [Fact]
    public async Task ShouldReturnNull_WhenSlugPageIsNotPublished()
    {
        A.CallTo(() => _pages.GetBySlugAsync("home", null)).Returns(Page("home", "draft"));

        (await _sut.GetBySlugAsync("home", DefaultHost)).Should().BeNull();
    }

    [Fact]
    public async Task ShouldReturnDto_WhenSlugPageIsPublished()
    {
        A.CallTo(() => _pages.GetBySlugAsync("home", null)).Returns(Page());

        var result = await _sut.GetBySlugAsync("home", DefaultHost);

        result!.Slug.Should().Be("home");
    }

    [Fact]
    public async Task ShouldResolveDefaultZone_WhenHostIsUnknown()
    {
        A.CallTo(() => _pages.GetHomeAsync(null)).Returns(Page());

        var result = await _sut.GetHomeAsync("UNKNOWN-EXAMPLE.com");

        result.Should().NotBeNull();
        A.CallTo(() => _pages.GetHomeAsync(null)).MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task ShouldResolveDefaultZone_WhenHostIsAnIpWithPort()
    {
        A.CallTo(() => _pages.GetHomeAsync(null)).Returns(Page());

        var result = await _sut.GetHomeAsync("10.0.0.1:8080");

        result.Should().NotBeNull();
        A.CallTo(() => _pages.GetHomeAsync(null)).MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task ShouldReturnHomeOfKnownDomain_WhenSlugPathIsRoot()
    {
        var domainHome = Page("home", "published", "example.com");
        A.CallTo(() => _pages.GetHomeAsync("example.com")).Returns(domainHome);
        A.CallTo(() => _pages.GetHomeAsync(null)).Returns(Page("home", "published", null));

        var result = await _sut.GetHomeAsync("example.com");

        result!.Id.Should().Be(domainHome.Id);
        A.CallTo(() => _pages.GetHomeAsync("example.com")).MustHaveHappenedOnceExactly();
        A.CallTo(() => _pages.GetHomeAsync(null)).MustNotHaveHappened();
    }

    [Fact]
    public async Task ShouldReturnNull_WhenKnownDomainHasNoHome()
    {
        A.CallTo(() => _pages.GetHomeAsync("shop.example.com")).Returns((Page?)null);
        A.CallTo(() => _pages.GetHomeAsync(null)).Returns(Page("home", "published", null));

        var result = await _sut.GetHomeAsync("shop.example.com");

        result.Should().BeNull();
        A.CallTo(() => _pages.GetHomeAsync(null)).MustNotHaveHappened();
    }

    [Fact]
    public async Task ShouldIsolateSlugPerZone_WhenSlugsDiffer()
    {
        var domainBlog = Page("blog", "published", "example.com");
        A.CallTo(() => _pages.GetBySlugAsync("blog", "example.com")).Returns(domainBlog);

        var result = await _sut.GetBySlugAsync("blog", "example.com");

        result!.Slug.Should().Be("blog");
        result.Id.Should().Be(domainBlog.Id);
    }

    [Fact]
    public async Task ShouldNotFallBack_WhenKnownDomainHasNoSuchSlug()
    {
        A.CallTo(() => _pages.GetBySlugAsync("about", "example.com")).Returns((Page?)null);
        A.CallTo(() => _pages.GetBySlugAsync("about", null)).Returns(Page("about", "published", null));

        var result = await _sut.GetBySlugAsync("about", "example.com");

        result.Should().BeNull();
        A.CallTo(() => _pages.GetBySlugAsync("about", null)).MustNotHaveHappened();
    }

    [Fact]
    public async Task ShouldResolveKnownDomain_WhenHostIsUppercase()
    {
        var domainHome = Page("home", "published", "example.com");
        A.CallTo(() => _pages.GetHomeAsync("example.com")).Returns(domainHome);

        var result = await _sut.GetHomeAsync("EXAMPLE.COM");

        result.Should().NotBeNull();
        A.CallTo(() => _pages.GetHomeAsync("example.com")).MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task ShouldResolveKnownDomain_WhenHostHasTrailingDot()
    {
        var domainHome = Page("home", "published", "example.com");
        A.CallTo(() => _pages.GetHomeAsync("example.com")).Returns(domainHome);

        var result = await _sut.GetHomeAsync("example.com.");

        result.Should().NotBeNull();
        A.CallTo(() => _pages.GetHomeAsync("example.com")).MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task ShouldEnforcePublishedGate_PerZone()
    {
        A.CallTo(() => _pages.GetBySlugAsync("blog", "example.com")).Returns(Page("blog", "draft", "example.com"));
        A.CallTo(() => _pages.GetBySlugAsync("blog", null)).Returns(Page("blog", "published", null));

        var result = await _sut.GetBySlugAsync("blog", "example.com");

        result.Should().BeNull();
    }

    [Fact]
    public async Task ShouldReturnDraftPreview_WhenPreviewingUnpublishedPage()
    {
        A.CallTo(() => _pages.GetByIdAsync("p1")).Returns(Page("home", "draft"));

        var result = await _sut.PreviewAsync("user", "p1");

        result!.Status.Should().Be("draft");
    }

    [Fact]
    public async Task ShouldReturnNull_WhenPreviewingMissingPage()
    {
        A.CallTo(() => _pages.GetByIdAsync("missing")).Returns((Page?)null);

        (await _sut.PreviewAsync("user", "missing")).Should().BeNull();
    }
}
