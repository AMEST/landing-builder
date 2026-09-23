using LandingBuilder.Api.Services;
using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;

namespace LandingBuilder.Tests.Api.Services;

public class PublicPagesAppServiceTests
{
    private readonly IPageRepository _pages = A.Fake<IPageRepository>();
    private readonly PublicPagesAppService _sut;

    public PublicPagesAppServiceTests() => _sut = new PublicPagesAppService(_pages);

    private static Page Page(string status = "published") => new()
    {
        Id = "p1",
        Slug = "home",
        Title = "Home",
        Status = status,
        Root = new BlockNode { Id = "root", Type = "section" }
    };

    [Fact]
    public async Task ShouldReturnNull_WhenHomePageDoesNotExist()
    {
        A.CallTo(() => _pages.GetHomeAsync()).Returns((Page?)null);

        (await _sut.GetHomeAsync()).Should().BeNull();
    }

    [Fact]
    public async Task ShouldReturnNull_WhenHomePageIsNotPublished()
    {
        A.CallTo(() => _pages.GetHomeAsync()).Returns(Page("draft"));

        (await _sut.GetHomeAsync()).Should().BeNull();
    }

    [Fact]
    public async Task ShouldReturnDto_WhenHomePageIsPublished()
    {
        A.CallTo(() => _pages.GetHomeAsync()).Returns(Page());

        var result = await _sut.GetHomeAsync();

        result!.Id.Should().Be("p1");
    }

    [Fact]
    public async Task ShouldReturnNull_WhenSlugPageIsNotPublished()
    {
        A.CallTo(() => _pages.GetBySlugAsync("home")).Returns(Page("draft"));

        (await _sut.GetBySlugAsync("home")).Should().BeNull();
    }

    [Fact]
    public async Task ShouldReturnDto_WhenSlugPageIsPublished()
    {
        A.CallTo(() => _pages.GetBySlugAsync("home")).Returns(Page());

        var result = await _sut.GetBySlugAsync("home");

        result!.Slug.Should().Be("home");
    }

    [Fact]
    public async Task ShouldReturnDraftPreview_WhenPreviewingUnpublishedPage()
    {
        A.CallTo(() => _pages.GetByIdAsync("p1")).Returns(Page("draft"));

        var result = await _sut.PreviewAsync("p1");

        result!.Status.Should().Be("draft");
    }

    [Fact]
    public async Task ShouldReturnNull_WhenPreviewingMissingPage()
    {
        A.CallTo(() => _pages.GetByIdAsync("missing")).Returns((Page?)null);

        (await _sut.PreviewAsync("missing")).Should().BeNull();
    }
}