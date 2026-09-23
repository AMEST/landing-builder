using LandingBuilder.Api.Mappers;
using LandingBuilder.Core.Models;

namespace LandingBuilder.Tests.Api.Mappers;

public class SubmissionMapperTests
{
    [Fact]
    public void ShouldMapNestedMetaCreatedAt_WhenMappingToSummary()
    {
        var createdAt = new DateTime(2024, 3, 4, 5, 6, 7, DateTimeKind.Utc);
        var submission = new Submission
        {
            Id = "sub-1",
            FormId = "form-1",
            PageId = "page-1",
            Data = new Dictionary<string, object> { ["name"] = "John" },
            Status = "new",
            Notes = "note",
            Meta = new SubmissionMeta { CreatedAt = createdAt, Ip = "1.2.3.4" }
        };

        var dto = submission.ToSummary();

        dto.Id.Should().Be("sub-1");
        dto.FormId.Should().Be("form-1");
        dto.PageId.Should().Be("page-1");
        dto.Data["name"].Should().Be("John");
        dto.Status.Should().Be("new");
        dto.Notes.Should().Be("note");
        dto.CreatedAt.Should().Be(createdAt);
    }
}