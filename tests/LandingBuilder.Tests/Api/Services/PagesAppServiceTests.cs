using LandingBuilder.Api.Services;
using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;
using LandingBuilder.Core.Services;
using LandingBuilder.Shared.DTOs;
using Microsoft.Extensions.Logging.Abstractions;

namespace LandingBuilder.Tests.Api.Services;

public class PagesAppServiceTests
{
    private readonly IPageRepository _repo = A.Fake<IPageRepository>();
    private readonly IVirtualHostRepository _hosts = A.Fake<IVirtualHostRepository>();
    private readonly PagesAppService _sut;

    private readonly IPageValidationAppService _validation = A.Fake<IPageValidationAppService>();

    public PagesAppServiceTests()
    {
        A.CallTo(() => _validation.ValidateAsync(A<string>._, A<Page>._, false)).Returns(new List<PageValidationIssueDto>());
        A.CallTo(() => _repo.UpdateAsync(A<Page>._)).ReturnsLazily((Page page) => Task.FromResult<Page?>(page));
        A.CallTo(() => _repo.GetHomeAsync(A<string?>._)).Returns((Page?)null);
        A.CallTo(() => _repo.SetHomeAsync(A<Page>._, A<bool>._)).Returns((Page?)null);
        _sut = new PagesAppService(_repo, _hosts, TestLanguage.EnglishPreferred(), A.Fake<IUserAccessAppService>(), _validation, NullLogger<PagesAppService>.Instance);
    }

    private static Page Page(string id = "p1", string slug = "slug", string? domain = null, string status = "draft", bool isHome = false) => new()
    {
        Id = id,
        Slug = slug,
        Domain = domain,
        Title = "Title",
        Status = status,
        IsHome = isHome,
        Root = new BlockNode { Id = "root", Type = "section" }
    };

    private static UpdatePageRequest UpdateRequest(string slug = "valid-slug", string? domain = null, BlockDto? root = null) =>
        new("Title", slug, "draft", domain, null, root ?? new BlockDto("root", "section", new Dictionary<string, object>()), 1);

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
        A.CallTo(() => _repo.SlugExistsAsync("taken", null)).Returns(true);

        var ex = await ThrowAsync(() => _sut.CreateAsync("user", new CreatePageRequest("taken", "Title")));

        ex.Code.Should().Be("slug_exists");
        ex.StatusCode.Should().Be(409);
    }

    [Fact]
    public async Task ShouldThrow_WhenCreateDomainIsInvalid()
    {
        var ex = await ThrowAsync(() => _sut.CreateAsync("user", new CreatePageRequest("valid-slug", "Title", "http://example.com")));

        ex.Code.Should().Be("invalid_domain");
    }

    [Fact]
    public async Task ShouldThrow_WhenCreateDomainIsUnknown()
    {
        A.CallTo(() => _hosts.DomainExistsAsync("example.com")).Returns(false);

        var ex = await ThrowAsync(() => _sut.CreateAsync("user", new CreatePageRequest("valid-slug", "Title", "example.com")));

        ex.Code.Should().Be("unknown_domain");
        ex.StatusCode.Should().Be(409);
    }

    [Fact]
    public async Task ShouldCreateInDomainZone_WhenDomainIsRegistered()
    {
        Page? created = null;
        A.CallTo(() => _hosts.DomainExistsAsync("example.com")).Returns(true);
        A.CallTo(() => _repo.SlugExistsAsync("new-page", "example.com")).Returns(false);
        A.CallTo(() => _repo.CreateAsync(A<Page>._)).Invokes((Page p) => created = p).Returns(Page());

        var result = await _sut.CreateAsync("user", new CreatePageRequest("new-page", "New", "Example.COM"));

        created!.Domain.Should().Be("example.com");
        created.Slug.Should().Be("new-page");
        result.Domain.Should().Be("example.com");
    }

    [Fact]
    public async Task ShouldCreateSameSlug_OnDifferentDomains()
    {
        Page? created = null;
        A.CallTo(() => _hosts.DomainExistsAsync("example.com")).Returns(true);
        A.CallTo(() => _repo.SlugExistsAsync("about", null)).Returns(false);
        A.CallTo(() => _repo.SlugExistsAsync("about", "example.com")).Returns(false);
        A.CallTo(() => _repo.CreateAsync(A<Page>._)).Invokes((Page p) => created = p).Returns(Page());

        await _sut.CreateAsync("user", new CreatePageRequest("about", "Default"));
        await _sut.CreateAsync("user", new CreatePageRequest("about", "Domain", "example.com"));

        A.CallTo(() => _repo.SlugExistsAsync("about", null)).MustHaveHappenedOnceExactly();
        A.CallTo(() => _repo.SlugExistsAsync("about", "example.com")).MustHaveHappenedOnceExactly();
        created!.Domain.Should().Be("example.com");
    }

    [Fact]
    public async Task ShouldRejectDuplicateSlug_InSameDomainZone()
    {
        A.CallTo(() => _hosts.DomainExistsAsync("example.com")).Returns(true);
        A.CallTo(() => _repo.SlugExistsAsync("about", "example.com")).Returns(true);

        var ex = await ThrowAsync(() => _sut.CreateAsync("user", new CreatePageRequest("about", "Title", "example.com")));

        ex.Code.Should().Be("slug_exists");
        ex.StatusCode.Should().Be(409);
    }

    [Fact]
    public async Task ShouldCreateDraftWithRootBlock_WhenRequestIsValid()
    {
        Page? created = null;
        A.CallTo(() => _repo.SlugExistsAsync(A<string>._, A<string?>._)).Returns(false);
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

        var result = await _sut.PublishAsync("user", "p1", 1);

        page.Status.Should().Be("published");
        page.PublishedAt.Should().NotBeNull();
        result!.Status.Should().Be("published");
    }

    [Fact]
    public async Task ShouldReturnNull_WhenPublishingMissingPage()
    {
        A.CallTo(() => _repo.GetByIdAsync("missing")).Returns((Page?)null);

        (await _sut.PublishAsync("user", "missing", 1)).Should().BeNull();
    }

    [Fact]
    public async Task ShouldResetStatus_WhenUnpublishing()
    {
        var page = Page(status: "published");
        page.PublishedAt = DateTime.UtcNow;
        A.CallTo(() => _repo.GetByIdAsync("p1")).Returns(page);

        await _sut.UnpublishAsync("user", "p1", 1);

        page.Status.Should().Be("draft");
        page.PublishedAt.Should().BeNull();
    }

    [Fact]
    public async Task ShouldDelegateToRepository_WhenSettingHome()
    {
        var home = Page("p1", "slug", "example.com", "published", true);
        A.CallTo(() => _repo.GetByIdAsync("p1")).Returns(Page(domain: "example.com"));
        A.CallTo(() => _repo.SetHomeAsync(A<Page>.That.Matches(page => page.Id == "p1" && page.Domain == "example.com"), true)).Returns(home);

        var result = await _sut.SetHomeAsync("user", "p1", 1);

        result!.IsHome.Should().BeTrue();
        A.CallTo(() => _repo.SetHomeAsync(A<Page>.That.Matches(page => page.Id == "p1" && page.Domain == "example.com"), true)).MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task ShouldThrow_VersionConflictAfterRestoringHome_WhenBothPageRevisionsChanged()
    {
        var candidate = Page("candidate");
        var former = Page("former", isHome: true);
        var demoted = Page("former");
        demoted.Revision = 2;
        var edited = Page("former");
        edited.CreatedAt = demoted.CreatedAt;
        edited.Revision = 3;
        A.CallTo(() => _repo.GetByIdAsync(candidate.Id)).Returns(candidate);
        A.CallTo(() => _repo.GetHomeAsync(null)).ReturnsNextFromSequence(former, null);
        A.CallTo(() => _repo.SetHomeAsync(former, false)).Returns(demoted);
        A.CallTo(() => _repo.GetByIdAsync(former.Id)).Returns(edited);
        A.CallTo(() => _repo.SetHomeAsync(edited, true)).Returns(edited);

        var error = await ThrowAsync(() => _sut.SetHomeAsync("user", candidate.Id, candidate.Revision));

        error.Code.Should().Be("version_conflict");
        A.CallTo(() => _repo.SetHomeAsync(demoted, true)).MustHaveHappenedOnceExactly();
        A.CallTo(() => _repo.SetHomeAsync(edited, true)).MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task ShouldThrow_IncompleteHomeChange_WhenPreviousHomeMoved()
    {
        var candidate = Page("candidate");
        var former = Page("former", isHome: true);
        var demoted = Page("former");
        var moved = Page("former", domain: "example.com");
        moved.CreatedAt = demoted.CreatedAt;
        A.CallTo(() => _repo.GetByIdAsync(candidate.Id)).Returns(candidate);
        A.CallTo(() => _repo.GetHomeAsync(null)).ReturnsNextFromSequence(former, null, null);
        A.CallTo(() => _repo.SetHomeAsync(former, false)).Returns(demoted);
        A.CallTo(() => _repo.GetByIdAsync(former.Id)).Returns(moved);

        var error = await ThrowAsync(() => _sut.SetHomeAsync("user", candidate.Id, candidate.Revision));

        error.Code.Should().Be("page_home_incomplete");
        A.CallTo(() => _repo.SetHomeAsync(moved, true)).MustNotHaveHappened();
    }

    [Fact]
    public async Task ShouldReturnNull_WhenSettingHomeOnMissingPage()
    {
        A.CallTo(() => _repo.GetByIdAsync("missing")).Returns((Page?)null);

        (await _sut.SetHomeAsync("user", "missing", 1)).Should().BeNull();
    }

    [Fact]
    public async Task ShouldAllowMoveHome_WhenTargetZoneHasNoHome()
    {
        var home = Page("p1", "home", status: "published", isHome: true);
        A.CallTo(() => _repo.GetByIdAsync("p1")).Returns(home);
        A.CallTo(() => _hosts.DomainExistsAsync("example.com")).Returns(true);
        A.CallTo(() => _repo.SlugExistsAsync("home", "example.com")).Returns(false);
        A.CallTo(() => _repo.GetHomeAsync("example.com")).Returns((Page?)null);

        var result = await _sut.UpdateAsync("user", "p1", UpdateRequest("home", "example.com"));

        result.Should().NotBeNull();
        home.Domain.Should().Be("example.com");
        home.IsHome.Should().BeTrue();
    }

    [Fact]
    public async Task ShouldThrow_WhenMovingHomeToZoneWithExistingHome()
    {
        var home = Page("p1", "home", status: "published", isHome: true);
        var existing = Page("p2", "welcome", "example.com", "published", true);
        A.CallTo(() => _repo.GetByIdAsync("p1")).Returns(home);
        A.CallTo(() => _hosts.DomainExistsAsync("example.com")).Returns(true);
        A.CallTo(() => _repo.SlugExistsAsync("home", "example.com")).Returns(false);
        A.CallTo(() => _repo.GetHomeAsync("example.com")).Returns(existing);

        var ex = await ThrowAsync(() => _sut.UpdateAsync("user", "p1", UpdateRequest("home", "example.com")));

        ex.Code.Should().Be("domain_has_home");
        ex.StatusCode.Should().Be(409);
    }

    [Fact]
    public async Task ShouldRejectMove_WhenSlugTakenInTargetZone()
    {
        A.CallTo(() => _repo.GetByIdAsync("p1")).Returns(Page("p1", "about"));
        A.CallTo(() => _hosts.DomainExistsAsync("example.com")).Returns(true);
        A.CallTo(() => _repo.SlugExistsAsync("about", "example.com")).Returns(true);

        var ex = await ThrowAsync(() => _sut.UpdateAsync("user", "p1", UpdateRequest("about", "example.com")));

        ex.Code.Should().Be("slug_exists");
        ex.StatusCode.Should().Be(409);
    }

    [Fact]
    public async Task ShouldAllowMove_WhenTargetZoneSlugFree()
    {
        var page = Page("p1", "about");
        A.CallTo(() => _repo.GetByIdAsync("p1")).Returns(page);
        A.CallTo(() => _hosts.DomainExistsAsync("example.com")).Returns(true);
        A.CallTo(() => _repo.SlugExistsAsync("about", "example.com")).Returns(false);

        var result = await _sut.UpdateAsync("user", "p1", UpdateRequest("about", "example.com"));

        result!.Domain.Should().Be("example.com");
        page.Domain.Should().Be("example.com");
    }

    [Fact]
    public async Task ShouldTreatEmptyDomain_AsDefaultZone_WhenMovingBack()
    {
        var page = Page("p1", "about", "example.com", "draft");
        A.CallTo(() => _repo.GetByIdAsync("p1")).Returns(page);
        A.CallTo(() => _repo.SlugExistsAsync("about", null)).Returns(false);

        var result = await _sut.UpdateAsync("user", "p1", UpdateRequest("about", ""));

        result!.Domain.Should().BeNull();
        page.Domain.Should().BeNull();
    }

    [Fact]
    public async Task ShouldCreateCopyWithSuffixSlug_WhenDuplicating()
    {
        Page? created = null;
        A.CallTo(() => _repo.GetByIdAsync("p1")).Returns(Page(slug: "original"));
        A.CallTo(() => _repo.SlugExistsAsync(A<string>._, A<string?>._)).Returns(false);
        A.CallTo(() => _repo.CreateAsync(A<Page>._)).Invokes((Page p) => created = p).Returns(Page());

        var result = await _sut.DuplicateAsync("user", "p1", 1);

        created!.Slug.Should().Be("original-2");
        created.Title.Should().Contain("копия");
        created.Status.Should().Be("draft");
        result!.Slug.Should().Be("original-2");
    }

    [Fact]
    public async Task ShouldKeepDomain_WhenDuplicating()
    {
        Page? created = null;
        A.CallTo(() => _repo.GetByIdAsync("p1")).Returns(Page(slug: "original", domain: "example.com"));
        A.CallTo(() => _repo.SlugExistsAsync(A<string>._, A<string?>._)).Returns(false);
        A.CallTo(() => _repo.CreateAsync(A<Page>._)).Invokes((Page p) => created = p).Returns(Page());

        await _sut.DuplicateAsync("user", "p1", 1);

        created!.Domain.Should().Be("example.com");
    }

    [Fact]
    public async Task ShouldSkipTakenSlugs_WhenDuplicating()
    {
        Page? created = null;
        A.CallTo(() => _repo.GetByIdAsync("p1")).Returns(Page(slug: "original"));
        A.CallTo(() => _repo.SlugExistsAsync("original-2", null)).Returns(true);
        A.CallTo(() => _repo.SlugExistsAsync("original-3", null)).Returns(false);
        A.CallTo(() => _repo.CreateAsync(A<Page>._)).Invokes((Page p) => created = p).Returns(Page());

        await _sut.DuplicateAsync("user", "p1", 1);

        created!.Slug.Should().Be("original-3");
    }

    [Fact]
    public async Task ShouldDeepCopyRoot_WhenDuplicating()
    {
        Page? created = null;
        var original = Page();
        original.Root.Children = new List<BlockNode> { new() { Id = "c", Type = "text" } };
        A.CallTo(() => _repo.GetByIdAsync("p1")).Returns(original);
        A.CallTo(() => _repo.SlugExistsAsync(A<string>._, A<string?>._)).Returns(false);
        A.CallTo(() => _repo.CreateAsync(A<Page>._)).Invokes((Page p) => created = p).Returns(Page());

        await _sut.DuplicateAsync("user", "p1", 1);

        created!.Root.Should().NotBeSameAs(original.Root);
        created.Root.Children.Should().NotBeSameAs(original.Root.Children);
        created.Root.Children![0].Id.Should().NotBe("c");
    }

    [Fact]
    public async Task ShouldReturnNull_WhenDuplicatingMissingPage()
    {
        A.CallTo(() => _repo.GetByIdAsync("missing")).Returns((Page?)null);

        (await _sut.DuplicateAsync("user", "missing", 1)).Should().BeNull();
    }

    [Fact]
    public async Task ShouldThrow_WhenReplaceTargetIsEmpty()
    {
        A.CallTo(() => _repo.GetByIdAsync("source")).Returns(Page("source"));

        var ex = await ThrowAsync(() => _sut.ReplaceAsync("user", "source", new ReplacePageRequest { ExpectedRevision = 1, TargetExpectedRevision = 1, TargetId = "" }));

        ex.Code.Should().Be("invalid_target");
    }

    [Fact]
    public async Task ShouldThrow_WhenReplaceTargetIsSamePage()
    {
        A.CallTo(() => _repo.GetByIdAsync("source")).Returns(Page("source"));

        var ex = await ThrowAsync(() => _sut.ReplaceAsync("user", "source", new ReplacePageRequest { ExpectedRevision = 1, TargetExpectedRevision = 1, TargetId = "source" }));

        ex.Code.Should().Be("invalid_target");
    }

    [Fact]
    public async Task ShouldReturnNull_WhenReplaceSourceIsMissing()
    {
        A.CallTo(() => _repo.GetByIdAsync("source")).Returns((Page?)null);

        (await _sut.ReplaceAsync("user", "source", new ReplacePageRequest { ExpectedRevision = 1, TargetExpectedRevision = 1, TargetId = "target" })).Should().BeNull();
    }

    [Fact]
    public async Task ShouldReturnNull_WhenReplaceTargetIsMissing()
    {
        A.CallTo(() => _repo.GetByIdAsync("source")).Returns(Page("source"));
        A.CallTo(() => _repo.GetByIdAsync("target")).Returns((Page?)null);

        (await _sut.ReplaceAsync("user", "source", new ReplacePageRequest { ExpectedRevision = 1, TargetExpectedRevision = 1, TargetId = "target" })).Should().BeNull();
    }

    [Fact]
    public async Task ShouldSwapIdentityAndArchiveTarget_WhenReplacing()
    {
        var source = Page("source", "source-slug", status: "draft");
        var target = Page("target", "target-slug", status: "published", isHome: true);
        target.Seo = new SeoData { Title = "target-seo" };
        A.CallTo(() => _repo.GetByIdAsync("source")).Returns(source);
        A.CallTo(() => _repo.GetByIdAsync("target")).Returns(target);
        A.CallTo(() => _repo.SlugExistsAsync(A<string>._, A<string?>._)).Returns(false);

        var result = await _sut.ReplaceAsync("user", "source", new ReplacePageRequest { ExpectedRevision = 1, TargetExpectedRevision = 1, TargetId = "target" });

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
    public async Task ShouldTakeOverDomain_WhenReplacing()
    {
        var source = Page("source", "source-slug");
        var target = Page("target", "target-slug", "example.com", "published");
        A.CallTo(() => _repo.GetByIdAsync("source")).Returns(source);
        A.CallTo(() => _repo.GetByIdAsync("target")).Returns(target);
        A.CallTo(() => _repo.SlugExistsAsync(A<string>._, A<string?>._)).Returns(false);

        await _sut.ReplaceAsync("user", "source", new ReplacePageRequest { ExpectedRevision = 1, TargetExpectedRevision = 1, TargetId = "target" });

        source.Domain.Should().Be("example.com");
        target.Domain.Should().Be("example.com");
    }

    [Theory]
    [InlineData(false, "version_conflict")]
    [InlineData(true, "page_replace_incomplete")]
    public async Task ShouldThrow_WithRecoveryOutcome_WhenArchivedTargetWasEdited(bool renamed, string expectedCode)
    {
        var source = Page("source", "source-slug");
        var target = Page("target", "target-slug", status: "published", isHome: true);
        var edited = Page("target", renamed ? "renamed" : "target-slug-old-2");
        edited.CreatedAt = target.CreatedAt;
        edited.Title = "Title (архив)";
        edited.Root.Id = "edited-root";
        edited.Revision = 3;
        A.CallTo(() => _repo.GetByIdAsync(source.Id)).Returns(source);
        A.CallTo(() => _repo.GetByIdAsync(target.Id)).ReturnsNextFromSequence(target, edited);
        A.CallTo(() => _repo.UpdateAsync(target)).Invokes(() => target.Revision = 2).Returns(target);
        A.CallTo(() => _repo.UpdateAsync(source)).Returns((Page?)null);
        A.CallTo(() => _repo.UpdateAsync(A<Page>.That.Matches(page => page.Id == target.Id &&
            page.Slug == "target-slug" && page.Revision == 2))).Returns((Page?)null);

        var error = await ThrowAsync(() => _sut.ReplaceAsync("user", source.Id,
            new ReplacePageRequest { TargetId = target.Id, ExpectedRevision = 1, TargetExpectedRevision = 1 }));

        error.Code.Should().Be(expectedCode);
        A.CallTo(() => _repo.UpdateAsync(A<Page>.That.Matches(page => page.Id == target.Id && page.Revision == 2
            && page.Slug == "target-slug"))).MustHaveHappenedOnceExactly();
        A.CallTo(() => _repo.UpdateAsync(A<Page>.That.Matches(page => page.Id == target.Id && page.Revision == 3
            && page.Slug == "target-slug" && page.Root.Id == "edited-root" && page.Status == "published" && page.IsHome)))
            .MustHaveHappened(renamed ? 0 : 1, Times.Exactly);
    }

    [Fact]
    public async Task ShouldReturnFalse_WhenDeletingMissingPage()
    {
        A.CallTo(() => _repo.GetByIdAsync("missing")).Returns((Page?)null);

        (await _sut.DeleteAsync("user", "missing", 1)).Should().BeFalse();
    }

    [Fact]
    public async Task ShouldThrow_WhenDeletingPublishedPage()
    {
        A.CallTo(() => _repo.GetByIdAsync("p1")).Returns(Page(status: "published"));

        var ex = await ThrowAsync(() => _sut.DeleteAsync("user", "p1", 1));

        ex.Code.Should().Be("page_published");
        ex.StatusCode.Should().Be(409);
    }

    [Fact]
    public async Task ShouldDelete_WhenPageIsDraft()
    {
        A.CallTo(() => _repo.GetByIdAsync("p1")).Returns(Page());
        A.CallTo(() => _repo.DeleteAsync("p1", 1)).Returns(true);

        (await _sut.DeleteAsync("user", "p1", 1)).Should().BeTrue();
    }

    [Theory]
    [InlineData("ru-RU, en-US;q=0.8", "Slug должен быть ^[a-z0-9-]{3,64}$")]
    [InlineData("en-US, ru-RU;q=0.8", "Slug must match ^[a-z0-9-]{3,64}$")]
    public async Task ShouldLocalizeError_WhenSlugIsInvalid(string acceptLanguage, string expectedMessage)
    {
        var sut = new PagesAppService(_repo, _hosts, TestLanguage.For(acceptLanguage), A.Fake<IUserAccessAppService>(), _validation, NullLogger<PagesAppService>.Instance);

        var ex = await ThrowAsync(() => sut.CreateAsync("user", new CreatePageRequest("INVALID", "Title")));

        ex.Code.Should().Be("invalid_slug");
        ex.Message.Should().Be(expectedMessage);
    }

    [Theory]
    [InlineData("ru-RU, en-US;q=0.8", "Слишком много блоков (максимум 200)")]
    [InlineData("en-US, ru-RU;q=0.8", "Too many blocks (maximum 200)")]
    public async Task ShouldLocalizeError_WhenTreeHasTooManyBlocks(string acceptLanguage, string expectedMessage)
    {
        var sut = new PagesAppService(_repo, _hosts, TestLanguage.For(acceptLanguage), A.Fake<IUserAccessAppService>(), _validation, NullLogger<PagesAppService>.Instance);
        A.CallTo(() => _repo.GetByIdAsync("p1")).Returns(Page());
        var root = new BlockDto("root", "section", new Dictionary<string, object>(),
            Enumerable.Range(0, BlockTreeValidator.MaxBlocks)
                .Select(i => new BlockDto($"n{i}", "text", new Dictionary<string, object>()))
                .ToList());

        var ex = await ThrowAsync(() => sut.UpdateAsync("user", "p1", UpdateRequest(root: root)));

        ex.Code.Should().Be("invalid_tree");
        ex.Message.Should().Be(expectedMessage);
    }

    [Theory]
    [InlineData("ru-RU, en-US;q=0.8", "Некорректная структура блоков: глубина больше 5 или дубликаты Id")]
    [InlineData("en-US, ru-RU;q=0.8", "Invalid tree structure (depth greater than 5 or duplicate IDs)")]
    public async Task ShouldLocalizeError_WhenTreeStructureIsInvalid(string acceptLanguage, string expectedMessage)
    {
        var sut = new PagesAppService(_repo, _hosts, TestLanguage.For(acceptLanguage), A.Fake<IUserAccessAppService>(), _validation, NullLogger<PagesAppService>.Instance);
        A.CallTo(() => _repo.GetByIdAsync("p1")).Returns(Page());

        var ex = await ThrowAsync(() =>
            sut.UpdateAsync("user", "p1", UpdateRequest(root: new BlockDto("", "section", new Dictionary<string, object>()))));

        ex.Code.Should().Be("invalid_tree");
        ex.Message.Should().Be(expectedMessage);
    }
}
