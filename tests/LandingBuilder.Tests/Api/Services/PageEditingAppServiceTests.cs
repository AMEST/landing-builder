using LandingBuilder.Api.Services;
using LandingBuilder.Core.Services;
using LandingBuilder.Shared.DTOs;

namespace LandingBuilder.Tests.Api.Services;

public class PageEditingAppServiceTests
{
    private readonly IPagesAppService _pages = A.Fake<IPagesAppService>();
    private readonly BlockDto _root = new("root", "section", [], [
        new("headline", "heading", new() { ["text"] = "Before", ["color"] = "red" }),
        new("section", "section", [], [new("text", "text", new() { ["html"] = "Keep" })])
    ]);
    private readonly PageEditingAppService _service;

    public PageEditingAppServiceTests()
    {
        var validation = A.Fake<IPageValidationAppService>();
        A.CallTo(() => validation.GetBlockDefaultsAsync("admin"))
            .Returns(new Dictionary<string, Dictionary<string, object>> { ["divider"] = new() { ["style"] = "solid" } });
        _service = new(_pages, validation);
        A.CallTo(() => _pages.GetAsync("admin", "page"))
            .Returns(new PageDto("page", "slug", "Title", null, "draft", false, default, default, null, null, _root, 8));
    }

    [Fact]
    public async Task Should_UpdateOnlyRequestedProperties_WhenPatchIsValid()
    {
        UpdatePageRequest? written = null;
        A.CallTo(() => _pages.UpdateAsync("admin", "page", A<UpdatePageRequest>._))
            .Invokes((string user, string id, UpdatePageRequest request) => written = request)
            .Returns(new PageSummaryDto("page", "slug", "Title", null, "draft", false, default, default, null, 9));

        var result = await _service.PatchAsync("admin", "page", 8, [
            new("update_block_props", "headline", Props: new() { ["text"] = "After" }),
            new("copy_block", "section", "root", 2),
            new("insert_block", ParentId: "root", Index: 3, Block: new("divider")),
            new("move_block", "headline", "root", 1),
            new("remove_block_props", "headline", Keys: ["color"])
        ]);

        written!.ExpectedRevision.Should().Be(8);
        written.Root.Children![0].Children![0].Props["html"].Should().Be("Keep");
        written.Root.Children[1].Props.Should().ContainSingle().Which.Value.Should().Be("After");
        written.Root.Children[2].Id.Should().NotBe("section");
        written.Root.Children[2].Children![0].Id.Should().NotBe("text");
        written.Root.Children[3].Id.Should().StartWith("blk_");
        written.Root.Children[3].Props["style"].Should().Be("solid");
        _root.Children![0].Props["text"].Should().Be("Before");
        result!.Page.Revision.Should().Be(9);
        A.CallTo(() => _pages.UpdateAsync("admin", "page", A<UpdatePageRequest>._)).MustHaveHappenedOnceExactly();
    }

    [Theory]
    [InlineData("cycle", "invalid_patch")]
    [InlineData("remove-root", "invalid_patch")]
    [InlineData("duplicate", BlockTreeValidator.InvalidStructure)]
    [InlineData("count", BlockTreeValidator.TooManyBlocks)]
    [InlineData("depth", BlockTreeValidator.InvalidStructure)]
    public async Task ShouldThrow_WithoutSaving_WhenAnOperationViolatesTreeConstraints(string scenario, string code)
    {
        PagePatchOperationDto invalid = scenario switch
        {
            "cycle" => new("move_block", "section", "text", 0),
            "remove-root" => new("remove_block", "root"),
            "duplicate" => new("insert_block", ParentId: "root", Index: 0, Block: new("heading", Id: "headline")),
            "count" => new("insert_block", ParentId: "root", Index: 0, Block: new("section",
                Children: Enumerable.Range(0, 200).Select(_ => new PagePatchBlockDto("heading")).ToList())),
            _ => new("insert_block", ParentId: "section", Index: 0, Block: Enumerable.Range(0, 4)
                .Aggregate(new PagePatchBlockDto("heading"), (child, _) => new("section", Children: [child])))
        };

        var error = await Assert.ThrowsAsync<DomainValidationException>(() => _service.PatchAsync("admin", "page", 8, [
            new("update_block_props", "headline", Props: new() { ["text"] = "After" }),
            invalid
        ]));

        error.Code.Should().Be(code);
        _root.Children![0].Props["text"].Should().Be("Before");
        A.CallTo(() => _pages.UpdateAsync(A<string>._, A<string>._, A<UpdatePageRequest>._)).MustNotHaveHappened();
    }

    [Fact]
    public async Task ShouldThrow_VersionConflict_WhenPageChanged()
    {
        var error = await Assert.ThrowsAsync<DomainValidationException>(() => _service.PatchAsync("admin", "page", 7, []));
        error.Code.Should().Be("version_conflict");
        A.CallTo(() => _pages.UpdateAsync(A<string>._, A<string>._, A<UpdatePageRequest>._)).MustNotHaveHappened();
    }
}
