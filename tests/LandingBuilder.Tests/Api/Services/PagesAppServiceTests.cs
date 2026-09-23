using LandingBuilder.Api.Services;
using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;
using LandingBuilder.Core.Services;
using LandingBuilder.Shared.DTOs;

namespace LandingBuilder.Tests.Api.Services;

public class PagesAppServiceTests
{
    private readonly IPageRepository _repo = A.Fake<IPageRepository>();
    private readonly PagesAppService _sut;

    public PagesAppServiceTests() => _sut = new PagesAppService(_repo);

    private static Page Page(string id = "p1", string slug = "slug", string status = "draft", bool isHome = false) => new()
    {
        Id = id,
        Slug = slug,
        Title = "Title",
        Status = status,
        IsHome = isHome,
        Root = new BlockNode { Id = "root", Type = "section" }
    };

    private static UpdatePageRequest UpdateRequest(string slug = "valid-slug", BlockDto? root = null) =>
        new("Title", slug, "draft", null, root ?? new BlockDto("root", "section", new Dictionary<string, object>()));

    private static async Task<DomainValidationException> ThrowAsync(Func<Task> act) =>
        await Assert.ThrowsAsync<DomainValidationException>(act);

    [Fact]
    public async Task ShouldReturnMappedSummaries_WhenListingPages()
    {
        A.CallTo(() => _repo.GetAllAsync()).Returns(new List<Page> { Page("p1"), Page("p2", "other") });

        var result = await _sut.ListAsync("user");

        result.Should().HaveCount(2);
        result.Select(p => p.Id).Should().Equal("p1", "p2");
    }

    [Fact]
    public async Task ShouldReturnNull_WhenPageDoesNotExist()
    {
        A.CallTo(() => _repo.GetByIdAsync("missing")).Returns((Page?)null);

        (await _sut.GetAsync("user", "missing")).Should().BeNull();
    }

    [Fact]
    public async Task ShouldReturnDto_WhenPageExists()
    {
        A.CallTo(() => _repo.GetByIdAsync("p1")).Returns(Page());

        var result = await _sut.GetAsync("user", "p1");

        result!.Id.Should().Be("p1");
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("BAD SLUG")]
    [InlineData("")]
    public async Task ShouldThrow_WhenCreateSlugIsInvalid(string slug)
    {
        var ex = await ThrowAsync(() => _sut.CreateAsync("user", new CreatePageRequest(slug, "Title")));

        ex.Code.Should().Be("invalid_slug");
    }

    [Fact]
    public async Task ShouldThrow_WhenCreateTitleIsBlank()
    {
        var ex = await ThrowAsync(() => _sut.CreateAsync("user", new CreatePageRequest("valid-slug", "  ")));

        ex.Code.Should().Be("invalid_title");
    }

    [Fact]
    public async Task ShouldThrow_WhenCreateSlugAlreadyExists()
    {
        A.CallTo(() => _repo.SlugExistsAsync("taken")).Returns(true);

        var ex = await ThrowAsync(() => _sut.CreateAsync("user", new CreatePageRequest("taken", "Title")));

        ex.Code.Should().Be("slug_exists");
        ex.StatusCode.Should().Be(409);
    }

    [Fact]
    public async Task ShouldCreateDraftWithRootBlock_WhenRequestIsValid()
    {
        Page? created = null;
        A.CallTo(() => _repo.SlugExistsAsync(A<string>._)).Returns(false);
        A.CallTo(() => _repo.CreateAsync(A<Page>._)).Invokes((Page p) => created = p).Returns(Page());

        var result = await _sut.CreateAsync("user", new CreatePageRequest("new-page", "New"));

        created.Should().NotBeNull();
        created!.Status.Should().Be("draft");
        created.Slug.Should().Be("new-page");
        created.Root.Id.Should().Be("blk_root");
        created.Root.Children.Should().NotBeNull();
        result.Slug.Should().Be("new-page");
    }

    [Fact]
    public async Task ShouldReturnNull_WhenUpdatingMissingPage()
    {
        A.CallTo(() => _repo.GetByIdAsync("missing")).Returns((Page?)null);

        (await _sut.UpdateAsync("user", "missing", UpdateRequest())).Should().BeNull();
    }

    [Fact]
    public async Task ShouldThrow_WhenUpdateSlugIsInvalid()
    {
        A.CallTo(() => _repo.GetByIdAsync("p1")).Returns(Page());

        var ex = await ThrowAsync(() => _sut.UpdateAsync("user", "p1", UpdateRequest("bad slug")));

        ex.Code.Should().Be("invalid_slug");
    }

    [Fact]
    public async Task ShouldThrow_WhenUpdateTreeIsInvalid()
    {
        A.CallTo(() => _repo.GetByIdAsync("p1")).Returns(Page());
        var invalidRoot = new BlockDto("", "section", new Dictionary<string, object>());

        var ex = await ThrowAsync(() => _sut.UpdateAsync("user", "p1", UpdateRequest(root: invalidRoot)));

        ex.Code.Should().Be("invalid_tree");
    }

    [Fact]
    public async Task ShouldUpdateAndReturnSummary_WhenRequestIsValid()
    {
        var page = Page();
        A.CallTo(() => _repo.GetByIdAsync("p1")).Returns(page);
        var request = UpdateRequest("updated-slug") with
        {
            Title = "Updated",
            Seo = new SeoDto("seo", "desc", "img")
        };

        var result = await _sut.UpdateAsync("user", "p1", request);

        result!.Slug.Should().Be("updated-slug");
        page.Title.Should().Be("Updated");
        page.Seo!.Title.Should().Be("seo");
        A.CallTo(() => _repo.UpdateAsync(page)).MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task ShouldClearSeo_WhenUpdateSeoIsNull()
    {
        var page = Page();
        page.Seo = new SeoData { Title = "old" };
        A.CallTo(() => _repo.GetByIdAsync("p1")).Returns(page);

        await _sut.UpdateAsync("user", "p1", UpdateRequest());

        page.Seo.Should().BeNull();
    }

    [Fact]
    public async Task ShouldSetPublishedStatus_WhenPublishing()
    {
        var page = Page();
        A.CallTo(() => _repo.GetByIdAsync("p1")).Returns(page);

        var result = await _sut.PublishAsync("user", "p1");

        page.Status.Should().Be("published");
        page.PublishedAt.Should().NotBeNull();
        result!.Status.Should().Be("published");
    }

    [Fact]
    public async Task ShouldReturnNull_WhenPublishingMissingPage()
    {
        A.CallTo(() => _repo.GetByIdAsync("missing")).Returns((Page?)null);

        (await _sut.PublishAsync("user", "missing")).Should().BeNull();
    }

    [Fact]
    public async Task ShouldResetStatus_WhenUnpublishing()
    {
        var page = Page(status: "published");
        page.PublishedAt = DateTime.UtcNow;
        A.CallTo(() => _repo.GetByIdAsync("p1")).Returns(page);

        await _sut.UnpublishAsync("user", "p1");

        page.Status.Should().Be("draft");
        page.PublishedAt.Should().BeNull();
    }

    [Fact]
    public async Task ShouldDelegateToRepository_WhenSettingHome()
    {
        var home = Page("p1", "slug", "published", true);
        A.CallTo(() => _repo.GetByIdAsync("p1")).Returns(Page());
        A.CallTo(() => _repo.SetHomeAsync("p1")).Returns(home);

        var result = await _sut.SetHomeAsync("user", "p1");

        result!.IsHome.Should().BeTrue();
        A.CallTo(() => _repo.SetHomeAsync("p1")).MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task ShouldReturnNull_WhenSettingHomeOnMissingPage()
    {
        A.CallTo(() => _repo.GetByIdAsync("missing")).Returns((Page?)null);

        (await _sut.SetHomeAsync("user", "missing")).Should().BeNull();
    }

    [Fact]
    public async Task ShouldCreateCopyWithSuffixSlug_WhenDuplicating()
    {
        Page? created = null;
        A.CallTo(() => _repo.GetByIdAsync("p1")).Returns(Page(slug: "original"));
        A.CallTo(() => _repo.SlugExistsAsync(A<string>._)).Returns(false);
        A.CallTo(() => _repo.CreateAsync(A<Page>._)).Invokes((Page p) => created = p).Returns(Page());

        var result = await _sut.DuplicateAsync("user", "p1");

        created!.Slug.Should().Be("original-2");
        created.Title.Should().Contain("копия");
        created.Status.Should().Be("draft");
        result.Slug.Should().Be("original-2");
    }

    [Fact]
    public async Task ShouldSkipTakenSlugs_WhenDuplicating()
    {
        Page? created = null;
        A.CallTo(() => _repo.GetByIdAsync("p1")).Returns(Page(slug: "original"));
        A.CallTo(() => _repo.SlugExistsAsync("original-2")).Returns(true);
        A.CallTo(() => _repo.SlugExistsAsync("original-3")).Returns(false);
        A.CallTo(() => _repo.CreateAsync(A<Page>._)).Invokes((Page p) => created = p).Returns(Page());

        await _sut.DuplicateAsync("user", "p1");

        created!.Slug.Should().Be("original-3");
    }

    [Fact]
    public async Task ShouldDeepCopyRoot_WhenDuplicating()
    {
        Page? created = null;
        var original = Page();
        original.Root.Children = new List<BlockNode> { new() { Id = "c", Type = "text" } };
        A.CallTo(() => _repo.GetByIdAsync("p1")).Returns(original);
        A.CallTo(() => _repo.SlugExistsAsync(A<string>._)).Returns(false);
        A.CallTo(() => _repo.CreateAsync(A<Page>._)).Invokes((Page p) => created = p).Returns(Page());

        await _sut.DuplicateAsync("user", "p1");

        created!.Root.Should().NotBeSameAs(original.Root);
        created.Root.Children.Should().NotBeSameAs(original.Root.Children);
        created.Root.Children![0].Id.Should().Be("c");
    }

    [Fact]
    public async Task ShouldReturnNull_WhenDuplicatingMissingPage()
    {
        A.CallTo(() => _repo.GetByIdAsync("missing")).Returns((Page?)null);

        (await _sut.DuplicateAsync("user", "missing")).Should().BeNull();
    }

    [Fact]
    public async Task ShouldThrow_WhenReplaceTargetIsEmpty()
    {
        A.CallTo(() => _repo.GetByIdAsync("source")).Returns(Page("source"));

        var ex = await ThrowAsync(() => _sut.ReplaceAsync("user", "source", new ReplacePageRequest { TargetId = "" }));

        ex.Code.Should().Be("invalid_target");
    }

    [Fact]
    public async Task ShouldThrow_WhenReplaceTargetIsSamePage()
    {
        A.CallTo(() => _repo.GetByIdAsync("source")).Returns(Page("source"));

        var ex = await ThrowAsync(() => _sut.ReplaceAsync("user", "source", new ReplacePageRequest { TargetId = "source" }));

        ex.Code.Should().Be("invalid_target");
    }

    [Fact]
    public async Task ShouldReturnNull_WhenReplaceSourceIsMissing()
    {
        A.CallTo(() => _repo.GetByIdAsync("source")).Returns((Page?)null);

        (await _sut.ReplaceAsync("user", "source", new ReplacePageRequest { TargetId = "target" })).Should().BeNull();
    }

    [Fact]
    public async Task ShouldReturnNull_WhenReplaceTargetIsMissing()
    {
        A.CallTo(() => _repo.GetByIdAsync("source")).Returns(Page("source"));
        A.CallTo(() => _repo.GetByIdAsync("target")).Returns((Page?)null);

        (await _sut.ReplaceAsync("user", "source", new ReplacePageRequest { TargetId = "target" })).Should().BeNull();
    }

    [Fact]
    public async Task ShouldSwapIdentityAndArchiveTarget_WhenReplacing()
    {
        var source = Page("source", "source-slug", "draft");
        var target = Page("target", "target-slug", "published", isHome: true);
        target.Seo = new SeoData { Title = "target-seo" };
        A.CallTo(() => _repo.GetByIdAsync("source")).Returns(source);
        A.CallTo(() => _repo.GetByIdAsync("target")).Returns(target);
        A.CallTo(() => _repo.SlugExistsAsync(A<string>._)).Returns(false);

        var result = await _sut.ReplaceAsync("user", "source", new ReplacePageRequest { TargetId = "target" });

        source.Slug.Should().Be("target-slug");
        source.Status.Should().Be("published");
        source.IsHome.Should().BeTrue();
        source.Seo!.Title.Should().Be("target-seo");
        target.Slug.Should().Be("target-slug-old-2");
        target.Status.Should().Be("draft");
        target.IsHome.Should().BeFalse();
        result!.Slug.Should().Be("target-slug");
    }

    [Fact]
    public async Task ShouldReturnFalse_WhenDeletingMissingPage()
    {
        A.CallTo(() => _repo.GetByIdAsync("missing")).Returns((Page?)null);

        (await _sut.DeleteAsync("user", "missing")).Should().BeFalse();
    }

    [Fact]
    public async Task ShouldThrow_WhenDeletingPublishedPage()
    {
        A.CallTo(() => _repo.GetByIdAsync("p1")).Returns(Page(status: "published"));

        var ex = await ThrowAsync(() => _sut.DeleteAsync("user", "p1"));

        ex.Code.Should().Be("page_published");
        ex.StatusCode.Should().Be(409);
    }

    [Fact]
    public async Task ShouldDelete_WhenPageIsDraft()
    {
        A.CallTo(() => _repo.GetByIdAsync("p1")).Returns(Page());
        A.CallTo(() => _repo.DeleteAsync("p1")).Returns(true);

        (await _sut.DeleteAsync("user", "p1")).Should().BeTrue();
    }
}