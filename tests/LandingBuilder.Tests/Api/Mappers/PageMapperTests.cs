using LandingBuilder.Api.Mappers;
using LandingBuilder.Core.Models;
using LandingBuilder.Shared.DTOs;

namespace LandingBuilder.Tests.Api.Mappers;

public class PageMapperTests
{
    private static Page CreatePage() => new()
    {
        Id = "507f1f77bcf86cd799439011",
        Slug = "my-page",
        Domain = "example.com",
        Title = "My Page",
        Status = "published",
        IsHome = true,
        CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
        UpdatedAt = new DateTime(2024, 1, 2, 0, 0, 0, DateTimeKind.Utc),
        PublishedAt = new DateTime(2024, 1, 3, 0, 0, 0, DateTimeKind.Utc),
        Seo = new SeoData { Title = "seo", Description = "desc", OgImage = "img" },
        Root = new BlockNode
        {
            Id = "root",
            Type = "section",
            Props = new Dictionary<string, object> { ["padding"] = "md" },
            Children = new List<BlockNode>
            {
                new() { Id = "child", Type = "text", Props = new Dictionary<string, object> { ["text"] = "hi" } }
            }
        }
    };

    [Fact]
    public void ShouldMapAllProperties_WhenMappingPageToDto()
    {
        var page = CreatePage();

        var dto = page.ToDto();

        dto.Id.Should().Be(page.Id);
        dto.Slug.Should().Be("my-page");
        dto.Domain.Should().Be("example.com");
        dto.Title.Should().Be("My Page");
        dto.Status.Should().Be("published");
        dto.IsHome.Should().BeTrue();
        dto.CreatedAt.Should().Be(page.CreatedAt);
        dto.UpdatedAt.Should().Be(page.UpdatedAt);
        dto.PublishedAt.Should().Be(page.PublishedAt);
        dto.Seo.Should().BeEquivalentTo(new SeoDto("seo", "desc", "img"));
        dto.Root.Id.Should().Be("root");
        dto.Root.Props["padding"].Should().Be("md");
        dto.Root.Children.Should().HaveCount(1);
        dto.Root.Children![0].Type.Should().Be("text");
    }

    [Fact]
    public void ShouldLeaveSeoNull_WhenPageHasNoSeo()
    {
        var page = CreatePage();
        page.Seo = null;

        page.ToDto().Seo.Should().BeNull();
    }

    [Fact]
    public void ShouldLeaveDomainNull_WhenPageHasNoDomain()
    {
        var page = CreatePage();
        page.Domain = null;

        page.ToDto().Domain.Should().BeNull();
    }

    [Fact]
    public void ShouldMapSummaryFields_WhenMappingPageToSummary()
    {
        var page = CreatePage();

        var summary = page.ToSummary();

        summary.Id.Should().Be(page.Id);
        summary.Slug.Should().Be(page.Slug);
        summary.Domain.Should().Be("example.com");
        summary.Title.Should().Be(page.Title);
        summary.Status.Should().Be(page.Status);
        summary.IsHome.Should().BeTrue();
        summary.PublishedAt.Should().Be(page.PublishedAt);
    }

    [Fact]
    public void ShouldRoundTripRoot_WhenMappingBlockThroughDto()
    {
        var block = CreatePage().Root;

        var node = block.ToBlockDto().ToBlockNode();

        node.Id.Should().Be(block.Id);
        node.Type.Should().Be(block.Type);
        node.Props["padding"].Should().Be("md");
        node.Children.Should().HaveCount(1);
        node.Children![0].Id.Should().Be("child");
    }

    [Fact]
    public void ShouldMapDtoBackToModel_WhenMappingPageDtoToEntity()
    {
        var dto = new PageDto(
            "id-1", "slug", "title", "example.com", "draft", false,
            DateTime.UtcNow, DateTime.UtcNow, null, null,
            new BlockDto("root", "section", new Dictionary<string, object> { ["a"] = "b" }));

        var entity = dto.ToEntity();

        entity.Id.Should().Be("id-1");
        entity.Slug.Should().Be("slug");
        entity.Domain.Should().Be("example.com");
        entity.Status.Should().Be("draft");
        entity.Root.Type.Should().Be("section");
        entity.Root.Props["a"].Should().Be("b");
    }
}