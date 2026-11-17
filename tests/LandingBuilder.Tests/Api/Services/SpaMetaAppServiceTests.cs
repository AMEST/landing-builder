using LandingBuilder.Api.Services;
using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;
using Microsoft.Extensions.Caching.Memory;

namespace LandingBuilder.Tests.Api.Services;

public class SpaMetaAppServiceTests
{
    private readonly IPageRepository _pages = A.Fake<IPageRepository>();
    private readonly IVirtualHostRepository _hosts = A.Fake<IVirtualHostRepository>();
    private readonly ISiteSettingsRepository _settings = A.Fake<ISiteSettingsRepository>();
    private readonly IMemoryCache _cache;
    private readonly SpaMetaAppService _sut;

    public SpaMetaAppServiceTests()
    {
        _cache = new MemoryCache(new MemoryCacheOptions());
        _sut = new SpaMetaAppService(_pages, _hosts, _settings, _cache, TestLanguage.EnglishPreferred());
        A.CallTo(() => _hosts.GetByDomainAsync(A<string>._)).Returns((VirtualHost?)null);
        A.CallTo(() => _hosts.GetByDomainAsync("example.com")).Returns(new VirtualHost { Id = "vh1", Domain = "example.com" });
    }

    private static SiteSettings Settings(string title = "Site", string? description = null, string? og = null) =>
        new() { SiteTitle = title, MetaDescription = description, OgImage = og };

    private static Page Page(string slug = "page", string title = "Page", string status = "published", string? domain = null, SeoData? seo = null) => new()
    {
        Id = "p1",
        Slug = slug,
        Domain = domain,
        Title = title,
        Status = status,
        Seo = seo,
        Root = new BlockNode { Id = "root", Type = "section" }
    };

    [Theory]
    [InlineData("ru-RU, en-US;q=0.8", "Лендинг")]
    [InlineData("en-US, ru-RU;q=0.8", "Landing")]
    public async Task ShouldUseDefaultTitle_WhenNothingConfigured(string acceptLanguage, string expectedTitle)
    {
        A.CallTo(() => _settings.GetAsync()).Returns((SiteSettings?)null);
        A.CallTo(() => _pages.GetHomeAsync(null)).Returns((Page?)null);
        var sut = new SpaMetaAppService(_pages, _hosts, _settings, _cache, TestLanguage.For(acceptLanguage));

        var result = await sut.GetForPathAsync("localhost", "/");

        result.Title.Should().Be(expectedTitle);
        result.Description.Should().BeNull();
        result.OgImage.Should().BeNull();
    }

    [Fact]
    public async Task ShouldComposePageAndSiteTitle_WhenBothPresent()
    {
        A.CallTo(() => _settings.GetAsync()).Returns(Settings("Site"));
        A.CallTo(() => _pages.GetHomeAsync(null)).Returns(Page("home", "Page"));

        var result = await _sut.GetForPathAsync("localhost", "/");

        result.Title.Should().Be("Page - Site");
    }

    [Fact]
    public async Task ShouldNotDuplicateTitle_WhenPageTitleEqualsSiteTitle()
    {
        A.CallTo(() => _settings.GetAsync()).Returns(Settings("Site"));
        A.CallTo(() => _pages.GetHomeAsync(null)).Returns(Page("home", "Site"));

        var result = await _sut.GetForPathAsync("localhost", "/");

        result.Title.Should().Be("Site");
    }

    [Fact]
    public async Task ShouldPreferSeoTitleOverPageTitle()
    {
        A.CallTo(() => _settings.GetAsync()).Returns(Settings("Site"));
        A.CallTo(() => _pages.GetHomeAsync(null)).Returns(Page("home", "Page", seo: new SeoData { Title = "Seo" }));

        var result = await _sut.GetForPathAsync("localhost", "/");

        result.Title.Should().Be("Seo - Site");
    }

    [Fact]
    public async Task ShouldFallBackToSiteDescriptionAndImage_WhenPageHasNone()
    {
        A.CallTo(() => _settings.GetAsync()).Returns(Settings("Site", "site-desc", "/site-og.png"));
        A.CallTo(() => _pages.GetHomeAsync(null)).Returns(Page("home", "Page"));

        var result = await _sut.GetForPathAsync("localhost", "/");

        result.Description.Should().Be("site-desc");
        result.OgImage.Should().Be("/site-og.png");
    }

    [Fact]
    public async Task ShouldPreferPageSeoDescriptionAndImage_WhenPresent()
    {
        A.CallTo(() => _settings.GetAsync()).Returns(Settings("Site", "site-desc", "/site-og.png"));
        A.CallTo(() => _pages.GetHomeAsync(null)).Returns(Page("home", "Page", seo: new SeoData
        {
            Description = "page-desc",
            OgImage = "/page-og.png"
        }));

        var result = await _sut.GetForPathAsync("localhost", "/");

        result.Description.Should().Be("page-desc");
        result.OgImage.Should().Be("/page-og.png");
    }

    [Fact]
    public async Task ShouldIgnoreUnpublishedPage_WhenBuildingMeta()
    {
        A.CallTo(() => _settings.GetAsync()).Returns(Settings("Site"));
        A.CallTo(() => _pages.GetHomeAsync(null)).Returns(Page("home", "Draft", "draft"));

        var result = await _sut.GetForPathAsync("localhost", "/");

        result.Title.Should().Be("Site");
    }

    [Fact]
    public async Task ShouldLookupSlug_WhenPathIsNotRoot()
    {
        A.CallTo(() => _settings.GetAsync()).Returns(Settings("Site"));
        A.CallTo(() => _pages.GetBySlugAsync("about", null)).Returns(Page("about", "About"));

        var result = await _sut.GetForPathAsync("localhost", "/about");

        result.Title.Should().Be("About - Site");
        A.CallTo(() => _pages.GetBySlugAsync("about", null)).MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task ShouldTrimTrailingSlash_WhenLookingUpSlug()
    {
        A.CallTo(() => _settings.GetAsync()).Returns(Settings("Site"));
        A.CallTo(() => _pages.GetBySlugAsync("about", null)).Returns(Page("about", "About"));

        await _sut.GetForPathAsync("localhost", "/about/");

        A.CallTo(() => _pages.GetBySlugAsync("about", null)).MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task ShouldIgnoreNestedPath_WhenSlugContainsSlash()
    {
        A.CallTo(() => _settings.GetAsync()).Returns(Settings("Site"));

        var result = await _sut.GetForPathAsync("localhost", "/a/b");

        result.Title.Should().Be("Site");
        A.CallTo(() => _pages.GetBySlugAsync(A<string>._, A<string?>._)).MustNotHaveHappened();
    }

    [Fact]
    public async Task ShouldTreatEmptyPathAsHome()
    {
        A.CallTo(() => _settings.GetAsync()).Returns(Settings("Site"));
        A.CallTo(() => _pages.GetHomeAsync(null)).Returns(Page("home", "Home"));

        var result = await _sut.GetForPathAsync("localhost", "");

        result.Title.Should().Be("Home - Site");
    }

    [Fact]
    public async Task ShouldResolveMeta_ByZone()
    {
        A.CallTo(() => _settings.GetAsync()).Returns(Settings("Site"));
        A.CallTo(() => _pages.GetBySlugAsync("about", null)).Returns(Page("about", "Default About"));
        A.CallTo(() => _pages.GetBySlugAsync("about", "example.com")).Returns(Page("about", "Domain About", domain: "example.com"));

        var defaultMeta = await _sut.GetForPathAsync("localhost", "/about");
        var domainMeta = await _sut.GetForPathAsync("example.com", "/about");

        defaultMeta.Title.Should().Be("Default About - Site");
        domainMeta.Title.Should().Be("Domain About - Site");
        A.CallTo(() => _pages.GetBySlugAsync("about", null)).MustHaveHappenedOnceExactly();
        A.CallTo(() => _pages.GetBySlugAsync("about", "example.com")).MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task ShouldNotLeakMeta_AcrossZones()
    {
        A.CallTo(() => _settings.GetAsync()).Returns(Settings("Site"));
        A.CallTo(() => _pages.GetBySlugAsync("about", "example.com")).Returns((Page?)null);
        A.CallTo(() => _pages.GetBySlugAsync("about", null)).Returns(Page("about", "Default About"));

        var result = await _sut.GetForPathAsync("example.com", "/about");

        result.Title.Should().Be("Site");
        A.CallTo(() => _pages.GetBySlugAsync("about", null)).MustNotHaveHappened();
    }

    [Fact]
    public async Task ShouldCacheLookups_PerZone()
    {
        A.CallTo(() => _settings.GetAsync()).Returns(Settings("Site"));
        A.CallTo(() => _pages.GetBySlugAsync("about", null)).Returns(Page("about", "Default About"));
        A.CallTo(() => _pages.GetBySlugAsync("about", "example.com")).Returns(Page("about", "Domain About", domain: "example.com"));

        await _sut.GetForPathAsync("localhost", "/about");
        await _sut.GetForPathAsync("example.com", "/about");
        await _sut.GetForPathAsync("localhost", "/about");
        await _sut.GetForPathAsync("example.com", "/about");

        A.CallTo(() => _settings.GetAsync()).MustHaveHappenedOnceExactly();
        A.CallTo(() => _pages.GetBySlugAsync("about", null)).MustHaveHappenedOnceExactly();
        A.CallTo(() => _pages.GetBySlugAsync("about", "example.com")).MustHaveHappenedOnceExactly();
    }
}