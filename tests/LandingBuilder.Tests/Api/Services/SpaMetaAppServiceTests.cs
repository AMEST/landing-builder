using LandingBuilder.Api.Services;
using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;
using Microsoft.Extensions.Caching.Memory;

namespace LandingBuilder.Tests.Api.Services;

public class SpaMetaAppServiceTests
{
    private readonly IPageRepository _pages = A.Fake<IPageRepository>();
    private readonly ISiteSettingsRepository _settings = A.Fake<ISiteSettingsRepository>();
    private readonly SpaMetaAppService _sut;

    public SpaMetaAppServiceTests()
    {
        _sut = new SpaMetaAppService(_pages, _settings, new MemoryCache(new MemoryCacheOptions()));
    }

    private static SiteSettings Settings(string title = "Site", string? description = null, string? og = null) =>
        new() { SiteTitle = title, MetaDescription = description, OgImage = og };

    private static Page Page(string title = "Page", string status = "published", SeoData? seo = null) => new()
    {
        Id = "p1",
        Slug = "page",
        Title = title,
        Status = status,
        Seo = seo,
        Root = new BlockNode { Id = "root", Type = "section" }
    };

    [Fact]
    public async Task ShouldUseDefaultTitle_WhenNothingConfigured()
    {
        A.CallTo(() => _settings.GetAsync()).Returns((SiteSettings?)null);
        A.CallTo(() => _pages.GetHomeAsync()).Returns((Page?)null);

        var result = await _sut.GetForPathAsync("/");

        result.Title.Should().Be("Лендинг");
        result.Description.Should().BeNull();
        result.OgImage.Should().BeNull();
    }

    [Fact]
    public async Task ShouldComposePageAndSiteTitle_WhenBothPresent()
    {
        A.CallTo(() => _settings.GetAsync()).Returns(Settings("Site"));
        A.CallTo(() => _pages.GetHomeAsync()).Returns(Page("Page"));

        var result = await _sut.GetForPathAsync("/");

        result.Title.Should().Be("Page - Site");
    }

    [Fact]
    public async Task ShouldNotDuplicateTitle_WhenPageTitleEqualsSiteTitle()
    {
        A.CallTo(() => _settings.GetAsync()).Returns(Settings("Site"));
        A.CallTo(() => _pages.GetHomeAsync()).Returns(Page("Site"));

        var result = await _sut.GetForPathAsync("/");

        result.Title.Should().Be("Site");
    }

    [Fact]
    public async Task ShouldPreferSeoTitleOverPageTitle()
    {
        A.CallTo(() => _settings.GetAsync()).Returns(Settings("Site"));
        A.CallTo(() => _pages.GetHomeAsync()).Returns(Page("Page", seo: new SeoData { Title = "Seo" }));

        var result = await _sut.GetForPathAsync("/");

        result.Title.Should().Be("Seo - Site");
    }

    [Fact]
    public async Task ShouldFallBackToSiteDescriptionAndImage_WhenPageHasNone()
    {
        A.CallTo(() => _settings.GetAsync()).Returns(Settings("Site", "site-desc", "/site-og.png"));
        A.CallTo(() => _pages.GetHomeAsync()).Returns(Page("Page"));

        var result = await _sut.GetForPathAsync("/");

        result.Description.Should().Be("site-desc");
        result.OgImage.Should().Be("/site-og.png");
    }

    [Fact]
    public async Task ShouldPreferPageSeoDescriptionAndImage_WhenPresent()
    {
        A.CallTo(() => _settings.GetAsync()).Returns(Settings("Site", "site-desc", "/site-og.png"));
        A.CallTo(() => _pages.GetHomeAsync()).Returns(Page("Page", seo: new SeoData
        {
            Description = "page-desc",
            OgImage = "/page-og.png"
        }));

        var result = await _sut.GetForPathAsync("/");

        result.Description.Should().Be("page-desc");
        result.OgImage.Should().Be("/page-og.png");
    }

    [Fact]
    public async Task ShouldIgnoreUnpublishedPage_WhenBuildingMeta()
    {
        A.CallTo(() => _settings.GetAsync()).Returns(Settings("Site"));
        A.CallTo(() => _pages.GetHomeAsync()).Returns(Page("Draft", "draft"));

        var result = await _sut.GetForPathAsync("/");

        result.Title.Should().Be("Site");
    }

    [Fact]
    public async Task ShouldLookupSlug_WhenPathIsNotRoot()
    {
        A.CallTo(() => _settings.GetAsync()).Returns(Settings("Site"));
        A.CallTo(() => _pages.GetBySlugAsync("about")).Returns(Page("About"));

        var result = await _sut.GetForPathAsync("/about");

        result.Title.Should().Be("About - Site");
        A.CallTo(() => _pages.GetBySlugAsync("about")).MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task ShouldTrimTrailingSlash_WhenLookingUpSlug()
    {
        A.CallTo(() => _settings.GetAsync()).Returns(Settings("Site"));
        A.CallTo(() => _pages.GetBySlugAsync("about")).Returns(Page("About"));

        await _sut.GetForPathAsync("/about/");

        A.CallTo(() => _pages.GetBySlugAsync("about")).MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task ShouldIgnoreNestedPath_WhenSlugContainsSlash()
    {
        A.CallTo(() => _settings.GetAsync()).Returns(Settings("Site"));

        var result = await _sut.GetForPathAsync("/a/b");

        result.Title.Should().Be("Site");
        A.CallTo(() => _pages.GetBySlugAsync(A<string>._)).MustNotHaveHappened();
    }

    [Fact]
    public async Task ShouldTreatEmptyPathAsHome()
    {
        A.CallTo(() => _settings.GetAsync()).Returns(Settings("Site"));
        A.CallTo(() => _pages.GetHomeAsync()).Returns(Page("Home"));

        var result = await _sut.GetForPathAsync("");

        result.Title.Should().Be("Home - Site");
    }

    [Fact]
    public async Task ShouldCacheLookups_WhenCalledRepeatedly()
    {
        A.CallTo(() => _settings.GetAsync()).Returns(Settings("Site"));
        A.CallTo(() => _pages.GetHomeAsync()).Returns(Page("Page"));

        await _sut.GetForPathAsync("/");
        await _sut.GetForPathAsync("/");

        A.CallTo(() => _settings.GetAsync()).MustHaveHappenedOnceExactly();
        A.CallTo(() => _pages.GetHomeAsync()).MustHaveHappenedOnceExactly();
    }
}