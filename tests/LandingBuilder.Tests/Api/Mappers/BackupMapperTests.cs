using System.Text.Json;
using LandingBuilder.Api.Mappers;
using LandingBuilder.Core.Models;
using LandingBuilder.Shared.DTOs;

namespace LandingBuilder.Tests.Api.Mappers;

public class BackupMapperTests
{
    [Fact]
    public void ShouldMapAllFields_WhenMappingToBackupDto()
    {
        var createdAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var submission = new Submission
        {
            Id = "sub-1",
            FormId = "form-1",
            PageId = null,
            Data = new Dictionary<string, object> { ["a"] = 1 },
            Status = "processed",
            Notes = "n",
            Meta = new SubmissionMeta
            {
                Ip = "ip",
                UserAgent = "ua",
                Referer = "ref",
                CreatedAt = createdAt
            }
        };

        var dto = submission.ToBackupDto();

        dto.Id.Should().Be("sub-1");
        dto.FormId.Should().Be("form-1");
        dto.PageId.Should().BeNull();
        dto.Status.Should().Be("processed");
        dto.Ip.Should().Be("ip");
        dto.UserAgent.Should().Be("ua");
        dto.Referer.Should().Be("ref");
        dto.CreatedAt.Should().Be(createdAt);
    }

    [Fact]
    public void ShouldNormalizeJsonElements_WhenMappingDtoToSubmission()
    {
        var data = JsonSerializer.Deserialize<Dictionary<string, object>>(
            """{"s":"text","i":42,"d":1.5,"b":true,"z":null,"o":{"inner":"v"},"arr":[1,"two"]}""")!;
        var dto = new BackupSubmissionDto(
            "sub-1", "form-1", null, data, "new", "", "ip", "ua", "ref", DateTime.UtcNow);

        var submission = dto.ToSubmission();

        submission.Data["s"].Should().Be("text");
        submission.Data["i"].Should().Be(42L);
        submission.Data["d"].Should().Be(1.5);
        submission.Data["b"].Should().Be(true);
        submission.Data["z"].Should().BeNull();
        submission.Data["o"].Should().BeOfType<Dictionary<string, object>>();
        submission.Data["arr"].Should().BeAssignableTo<List<object>>();
    }

    [Fact]
    public void ShouldReturnEmptyDictionary_WhenDataIsEmpty()
    {
        var dto = new BackupSubmissionDto(
            "sub-1", "form-1", null, new Dictionary<string, object>(), "new", "", "ip", "ua", "ref", DateTime.UtcNow);

        dto.ToSubmission().Data.Should().BeEmpty();
    }
}