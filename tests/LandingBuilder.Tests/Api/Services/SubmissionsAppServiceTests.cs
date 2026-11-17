using System.Text;
using LandingBuilder.Api.Services;
using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;
using LandingBuilder.Core.Services;
using LandingBuilder.Shared.DTOs;

namespace LandingBuilder.Tests.Api.Services;

public class SubmissionsAppServiceTests
{
    private readonly ISubmissionRepository _submissions = A.Fake<ISubmissionRepository>();
    private readonly IFormRepository _forms = A.Fake<IFormRepository>();
    private readonly SubmissionsAppService _sut;

    public SubmissionsAppServiceTests() =>
        _sut = new SubmissionsAppService(_submissions, _forms, TestLanguage.EnglishPreferred(), A.Fake<IUserAccessAppService>());

    private static Submission CreateSubmission(string id = "s1") => new()
    {
        Id = id,
        FormId = "form-1",
        Data = new Dictionary<string, object> { ["name"] = "John" },
        Status = "new",
        Notes = "note",
        Meta = new SubmissionMeta { CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc) }
    };

    [Fact]
    public async Task ShouldClampPagingAndReturnItems_WhenListing()
    {
        A.CallTo(() => _submissions.GetPagedAsync(null, null, null, null, 1, 100))
            .Returns(new List<Submission> { CreateSubmission() });
        A.CallTo(() => _submissions.CountAsync(null, null, null, null)).Returns(1L);

        var result = await _sut.ListAsync("user", null, null, null, null, 0, 500);

        result.Page.Should().Be(1);
        result.PageSize.Should().Be(100);
        result.Total.Should().Be(1);
        result.Items.Should().HaveCount(1);
    }

    [Fact]
    public async Task ShouldExportCsvWithFormLabels_WhenFormProvided()
    {
        var form = new Form
        {
            Id = "form-1",
            Name = "Contact",
            Fields = new List<FormField> { new() { Key = "name", Label = "Имя" } }
        };
        A.CallTo(() => _forms.GetByIdAsync("form-1")).Returns(form);
        A.CallTo(() => _submissions.GetAllAsync("form-1", "new", null, null))
            .Returns(new List<Submission> { CreateSubmission() });

        var result = await _sut.ExportCsvAsync("user", "form-1", "new");

        result.Content.Take(3).Should().Equal(0xEF, 0xBB, 0xBF);
        var csv = Encoding.UTF8.GetString(result.Content);
        csv.Should().Contain("\"Имя\"");
        csv.Should().Contain("\"John\"");
        result.FileName.Should().StartWith("заявки-").And.EndWith(".csv");
    }

    [Fact]
    public async Task ShouldBuildColumnsFromData_WhenFormIdNotProvided()
    {
        A.CallTo(() => _submissions.GetAllAsync(null, null, null, null))
            .Returns(new List<Submission> { CreateSubmission() });

        var result = await _sut.ExportCsvAsync("user", null, null);

        var csv = Encoding.UTF8.GetString(result.Content);
        csv.Should().Contain("\"name\"");
    }

    [Fact]
    public async Task ShouldIgnoreMissingForm_WhenExportingGlobalCsv()
    {
        A.CallTo(() => _forms.GetByIdAsync("form-1")).Returns((Form?)null);
        A.CallTo(() => _submissions.GetAllAsync("form-1", null, null, null))
            .Returns(new List<Submission> { CreateSubmission() });

        var result = await _sut.ExportCsvAsync("user", "form-1", null);

        result.Content.Should().NotBeEmpty();
    }

    [Fact]
    public async Task ShouldReturnNull_WhenPatchingMissingSubmission()
    {
        A.CallTo(() => _submissions.GetByIdAsync("missing")).Returns((Submission?)null);

        (await _sut.PatchAsync("user", "missing", new SubmissionPatchRequest("processed", null))).Should().BeNull();
    }

    [Fact]
    public async Task ShouldThrow_WhenPatchStatusIsInvalid()
    {
        A.CallTo(() => _submissions.GetByIdAsync("s1")).Returns(CreateSubmission());

        var act = () => _sut.PatchAsync("user", "s1", new SubmissionPatchRequest("bogus", null));

        var ex = (await act.Should().ThrowAsync<DomainValidationException>()).Which;
        ex.Code.Should().Be("invalid_status");
    }

    [Fact]
    public async Task ShouldUpdateStatusAndNotes_WhenPatchIsValid()
    {
        var submission = CreateSubmission();
        A.CallTo(() => _submissions.GetByIdAsync("s1")).Returns(submission);

        var result = await _sut.PatchAsync("user", "s1", new SubmissionPatchRequest("processed", "done"));

        submission.Status.Should().Be("processed");
        submission.Notes.Should().Be("done");
        result!.Status.Should().Be("processed");
        A.CallTo(() => _submissions.UpdateAsync(submission)).MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task ShouldKeepNotesAndStatus_WhenPatchFieldsAreNull()
    {
        var submission = CreateSubmission();
        A.CallTo(() => _submissions.GetByIdAsync("s1")).Returns(submission);

        await _sut.PatchAsync("user", "s1", new SubmissionPatchRequest(null, null));

        submission.Status.Should().Be("new");
        submission.Notes.Should().Be("note");
    }

    [Fact]
    public async Task ShouldDelegate_WhenDeletingSubmission()
    {
        A.CallTo(() => _submissions.DeleteAsync("s1")).Returns(true);

        (await _sut.DeleteAsync("user", "s1")).Should().BeTrue();
    }

    [Theory]
    [InlineData("ru-RU, en-US;q=0.8", "Допустимые статусы: new, processed, spam")]
    [InlineData("en-US, ru-RU;q=0.8", "Allowed statuses: new, processed, spam")]
    public async Task ShouldLocalizeError_WhenPatchStatusIsInvalid(string acceptLanguage, string expectedMessage)
    {
        var sut = new SubmissionsAppService(_submissions, _forms, TestLanguage.For(acceptLanguage), A.Fake<IUserAccessAppService>());
        A.CallTo(() => _submissions.GetByIdAsync("s1")).Returns(CreateSubmission());

        var act = () => sut.PatchAsync("user", "s1", new SubmissionPatchRequest("bogus", null));
        var ex = (await act.Should().ThrowAsync<DomainValidationException>()).Which;

        ex.Code.Should().Be("invalid_status");
        ex.Message.Should().Be(expectedMessage);
    }
}
