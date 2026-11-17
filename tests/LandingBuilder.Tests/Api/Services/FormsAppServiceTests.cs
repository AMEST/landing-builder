using LandingBuilder.Api.Services;
using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;
using LandingBuilder.Core.Services;
using LandingBuilder.Core.Settings;
using LandingBuilder.Shared.DTOs;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace LandingBuilder.Tests.Api.Services;

public class FormsAppServiceTests
{
    private readonly IFormRepository _forms = A.Fake<IFormRepository>();
    private readonly ISubmissionRepository _submissions = A.Fake<ISubmissionRepository>();
    private readonly FormsAppService _sut;

    public FormsAppServiceTests() => _sut = CreateSut(TestLanguage.For(TestLanguage.Russian));

    /// <summary>
    /// Русский Accept-Language в тестах этого класса: проверки ниже сверяют русские
    /// формулировки ошибок. Для англоязычных текстов собираем сервис через <see cref="CreateSut"/>
    /// с нужным заголовком.
    /// </summary>
    private FormsAppService CreateSut(IPreferredLanguageService language) =>
        new(_forms, _submissions, new RateLimiter(),
            new TelegramNotifier(new HttpClient(), NullLogger<TelegramNotifier>.Instance, Options.Create(new TelegramOptions())),
            language, A.Fake<IUserAccessAppService>());

    private static Form CreateForm(params FormField[] fields) => new()
    {
        Id = "form-1",
        Name = "Contact",
        Fields = fields.Length == 0
            ? new List<FormField> { new() { Key = "name", Label = "Name", Type = "text", Required = true } }
            : fields.ToList(),
        SubmitLabel = "Send",
        SuccessMessage = "Thanks",
        AntiSpam = new AntiSpamConfig { HoneypotField = "website", MinSubmitTimeMs = 2000 }
    };

    private static FormFieldDto Field(
        string key = "k", string label = "L", string type = "text", bool required = false, List<string>? options = null) =>
        new(key, label, type, required, null, options, null);

    private static FormFullDto FullDto(List<FormFieldDto>? fields = null, string name = "Contact") => new(
        "", name, DateTime.UtcNow,
        fields ?? new List<FormFieldDto> { Field("name", "Name", required: true) },
        "Send", "Thanks", null, null);

    private static async Task<DomainValidationException> ThrowAsync(Func<Task> act) =>
        await Assert.ThrowsAsync<DomainValidationException>(act);

    [Fact]
    public async Task ShouldReturnMappedForms_WhenListing()
    {
        A.CallTo(() => _forms.GetAllAsync()).Returns(new List<Form> { CreateForm() });

        var result = await _sut.ListAsync("user");

        result.Should().HaveCount(1);
        result[0].Id.Should().Be("form-1");
    }

    [Fact]
    public async Task ShouldReturnNull_WhenFormDoesNotExist()
    {
        A.CallTo(() => _forms.GetByIdAsync("missing")).Returns((Form?)null);

        (await _sut.GetAsync("user", "missing")).Should().BeNull();
    }

    [Fact]
    public async Task ShouldThrow_WhenFormNameIsMissing()
    {
        var ex = await ThrowAsync(() => _sut.CreateAsync("user", FullDto(name: "  ")));

        ex.Code.Should().Be("invalid_form");
        ex.Message.Should().Contain("Название");
    }

    [Fact]
    public async Task ShouldThrow_WhenFormHasNoFields()
    {
        var ex = await ThrowAsync(() => _sut.CreateAsync("user", FullDto(fields: new List<FormFieldDto>())));

        ex.Code.Should().Be("invalid_form");
        ex.Message.Should().Contain("хотя бы одно поле");
    }

    [Fact]
    public async Task ShouldThrow_WhenFieldKeyOrLabelIsMissing()
    {
        var dto = FullDto(new List<FormFieldDto> { Field(key: " ") });

        var ex = await ThrowAsync(() => _sut.CreateAsync("user", dto));

        ex.Message.Should().Contain("key и label");
    }

    [Fact]
    public async Task ShouldThrow_WhenFieldKeysAreDuplicated()
    {
        var dto = FullDto(new List<FormFieldDto> { Field("dup", "A"), Field("dup", "B") });

        var ex = await ThrowAsync(() => _sut.CreateAsync("user", dto));

        ex.Message.Should().Contain("дублируется");
    }

    [Fact]
    public async Task ShouldThrow_WhenFieldTypeIsUnsupported()
    {
        var dto = FullDto(new List<FormFieldDto> { Field("k", "L", "unsupported") });

        var ex = await ThrowAsync(() => _sut.CreateAsync("user", dto));

        ex.Message.Should().Contain("не поддерживается");
    }

    [Fact]
    public async Task ShouldThrow_WhenSelectHasFewerThanTwoOptions()
    {
        var dto = FullDto(new List<FormFieldDto> { Field("k", "L", "select", options: new List<string> { "a" }) });

        var ex = await ThrowAsync(() => _sut.CreateAsync("user", dto));

        ex.Message.Should().Contain("минимум 2 варианта");
    }

    [Fact]
    public async Task ShouldThrow_WhenSelectHasEmptyOption()
    {
        var dto = FullDto(new List<FormFieldDto> { Field("k", "L", "select", options: new List<string> { "a", " " }) });

        var ex = await ThrowAsync(() => _sut.CreateAsync("user", dto));

        ex.Message.Should().Contain("пустой вариант");
    }

    [Fact]
    public async Task ShouldCreateFormWithFreshIdentity_WhenRequestIsValid()
    {
        Form? created = null;
        A.CallTo(() => _forms.CreateAsync(A<Form>._)).Invokes((Form f) => created = f).Returns(CreateForm());

        var result = await _sut.CreateAsync("user", FullDto());

        created.Should().NotBeNull();
        created!.Id.Should().BeEmpty();
        created.Name.Should().Be("Contact");
        created.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
        result.Name.Should().Be("Contact");
    }

    [Fact]
    public async Task ShouldReturnNull_WhenUpdatingMissingForm()
    {
        A.CallTo(() => _forms.GetByIdAsync("missing")).Returns((Form?)null);

        (await _sut.UpdateAsync("user", "missing", FullDto())).Should().BeNull();
    }

    [Fact]
    public async Task ShouldThrow_WhenUpdatingWithInvalidForm()
    {
        A.CallTo(() => _forms.GetByIdAsync("form-1")).Returns(CreateForm());

        var ex = await ThrowAsync(() => _sut.UpdateAsync("user", "form-1", FullDto(name: "")));

        ex.Code.Should().Be("invalid_form");
    }

    [Fact]
    public async Task ShouldUpdateFields_WhenRequestIsValid()
    {
        var form = CreateForm();
        A.CallTo(() => _forms.GetByIdAsync("form-1")).Returns(form);
        var dto = FullDto(new List<FormFieldDto> { Field("email", "Email", "email", required: true) }) with
        {
            Name = "Updated",
            SubmitLabel = "Go",
            SuccessMessage = "Done"
        };

        var result = await _sut.UpdateAsync("user", "form-1", dto);

        form.Name.Should().Be("Updated");
        form.Fields[0].Key.Should().Be("email");
        form.SubmitLabel.Should().Be("Go");
        result!.Name.Should().Be("Updated");
    }

    [Fact]
    public async Task ShouldDelegate_WhenDeletingForm()
    {
        A.CallTo(() => _forms.DeleteAsync("form-1")).Returns(true);

        (await _sut.DeleteAsync("user", "form-1")).Should().BeTrue();
    }

    [Fact]
    public async Task ShouldReturnNull_WhenListingSubmissionsOfMissingForm()
    {
        A.CallTo(() => _forms.GetByIdAsync("missing")).Returns((Form?)null);

        (await _sut.FormSubmissionsAsync("user", "missing", 1, 20, null)).Should().BeNull();
    }

    [Fact]
    public async Task ShouldClampPaging_WhenOutOfRangeValuesPassed()
    {
        A.CallTo(() => _forms.GetByIdAsync("form-1")).Returns(CreateForm());
        A.CallTo(() => _submissions.GetByFormIdAsync("form-1", A<int>._, A<int>._, A<string?>._))
            .Returns(new List<Submission>());
        A.CallTo(() => _submissions.CountByFormIdAsync("form-1", A<string?>._)).Returns(0L);

        var result = await _sut.FormSubmissionsAsync("user", "form-1", 0, 1000, null);

        result!.Page.Should().Be(1);
        result.PageSize.Should().Be(100);
        A.CallTo(() => _submissions.GetByFormIdAsync("form-1", 1, 100, null)).MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task ShouldReturnNull_WhenExportingCsvOfMissingForm()
    {
        A.CallTo(() => _forms.GetByIdAsync("missing")).Returns((Form?)null);

        (await _sut.ExportFormCsvAsync("user", "missing", null)).Should().BeNull();
    }

    [Fact]
    public async Task ShouldReturnCsvWithBom_WhenExportingForm()
    {
        A.CallTo(() => _forms.GetByIdAsync("form-1")).Returns(CreateForm());
        A.CallTo(() => _submissions.GetByFormIdAsync("form-1", 1, 10000, null))
            .Returns(new List<Submission> { new() { Id = "s1", Status = "new", Data = new() { ["name"] = "John" } } });

        var result = await _sut.ExportFormCsvAsync("user", "form-1", null);

        result.Should().NotBeNull();
        result!.Content.Take(3).Should().Equal(0xEF, 0xBB, 0xBF);
        result.FileName.Should().Contain("Contact").And.Contain("заявки");
    }

    [Fact]
    public async Task ShouldReturnNull_WhenPublicFormMissing()
    {
        A.CallTo(() => _forms.GetByIdAsync("missing")).Returns((Form?)null);

        (await _sut.GetPublicAsync("missing")).Should().BeNull();
    }

    [Fact]
    public async Task ShouldHideInternalData_WhenMappingPublicForm()
    {
        A.CallTo(() => _forms.GetByIdAsync("form-1")).Returns(CreateForm());

        var result = await _sut.GetPublicAsync("form-1");

        result!.Id.Should().Be("form-1");
        result.Fields.Should().HaveCount(1);
    }

    [Fact]
    public async Task ShouldThrow_WhenSubmittingToMissingForm()
    {
        A.CallTo(() => _forms.GetByIdAsync("missing")).Returns((Form?)null);

        var ex = await ThrowAsync(() => _sut.SubmitAsync("missing", new Dictionary<string, object>(), "1.1.1.1", null, null));

        ex.Code.Should().Be("form_not_found");
        ex.StatusCode.Should().Be(404);
    }

    [Fact]
    public async Task ShouldReturnFakeSuccessWithoutSaving_WhenHoneypotFilled()
    {
        A.CallTo(() => _forms.GetByIdAsync("form-1")).Returns(CreateForm());
        var body = new Dictionary<string, object> { ["website"] = "spam", ["name"] = "John" };

        var result = await _sut.SubmitAsync("form-1", body, "1.1.1.2", null, null);

        result.Success.Should().BeTrue();
        A.CallTo(() => _submissions.CreateAsync(A<Submission>._)).MustNotHaveHappened();
    }

    [Fact]
    public async Task ShouldReturnFakeSuccessWithoutSaving_WhenSubmittedTooFast()
    {
        A.CallTo(() => _forms.GetByIdAsync("form-1")).Returns(CreateForm());
        var body = new Dictionary<string, object>
        {
            ["name"] = "John",
            ["_pageOpenedAt"] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        };

        var result = await _sut.SubmitAsync("form-1", body, "1.1.1.3", null, null);

        result.Success.Should().BeTrue();
        A.CallTo(() => _submissions.CreateAsync(A<Submission>._)).MustNotHaveHappened();
    }

    [Fact]
    public async Task ShouldThrow_WhenRequiredFieldIsMissing()
    {
        A.CallTo(() => _forms.GetByIdAsync("form-1")).Returns(CreateForm());

        var ex = await ThrowAsync(() => _sut.SubmitAsync("form-1", new Dictionary<string, object>(), "1.1.1.4", null, null));

        ex.Code.Should().Be("validation_error");
        ex.Message.Should().Contain("Name");
    }

    [Fact]
    public async Task ShouldThrow_WhenEmailIsInvalid()
    {
        var form = CreateForm(new FormField { Key = "email", Label = "Email", Type = "email" });
        A.CallTo(() => _forms.GetByIdAsync("form-1")).Returns(form);
        var body = new Dictionary<string, object> { ["email"] = "not-an-email" };

        var ex = await ThrowAsync(() => _sut.SubmitAsync("form-1", body, "1.1.1.5", null, null));

        ex.Message.Should().Contain("email");
    }

    [Fact]
    public async Task ShouldThrow_WhenNumberIsInvalid()
    {
        var form = CreateForm(new FormField { Key = "age", Label = "Age", Type = "number" });
        A.CallTo(() => _forms.GetByIdAsync("form-1")).Returns(form);
        var body = new Dictionary<string, object> { ["age"] = "abc" };

        var ex = await ThrowAsync(() => _sut.SubmitAsync("form-1", body, "1.1.1.6", null, null));

        ex.Message.Should().Contain("числом");
    }

    [Fact]
    public async Task ShouldThrow_WhenRequiredCheckboxIsMissing()
    {
        var form = CreateForm(new FormField { Key = "agree", Label = "Agree", Type = "checkbox", Required = true });
        A.CallTo(() => _forms.GetByIdAsync("form-1")).Returns(form);

        var ex = await ThrowAsync(() => _sut.SubmitAsync("form-1", new Dictionary<string, object>(), "1.1.1.7", null, null));

        ex.Message.Should().Contain("согласие");
    }

    [Fact]
    public async Task ShouldSaveSanitizedSubmission_WhenRequestIsValid()
    {
        var form = CreateForm(
            new FormField { Key = "name", Label = "Name", Type = "text", Required = true },
            new FormField { Key = "age", Label = "Age", Type = "number" },
            new FormField { Key = "agree", Label = "Agree", Type = "checkbox" },
            new FormField { Key = "topic", Label = "Topic", Type = "select", Options = new List<string> { "a", "b" } });
        A.CallTo(() => _forms.GetByIdAsync("form-1")).Returns(form);
        Submission? saved = null;
        A.CallTo(() => _submissions.CreateAsync(A<Submission>._))
            .Invokes((Submission s) => saved = s).Returns(new Submission());
        var body = new Dictionary<string, object>
        {
            ["name"] = "<John>",
            ["age"] = "25",
            ["agree"] = "true",
            ["topic"] = "a"
        };

        var result = await _sut.SubmitAsync("form-1", body, "1.1.1.8", "agent", "ref");

        result.Success.Should().BeTrue();
        saved.Should().NotBeNull();
        saved!.FormId.Should().Be("form-1");
        saved.Status.Should().Be("new");
        saved.Data["name"].Should().Be("&lt;John&gt;");
        saved.Data["age"].Should().Be(25d);
        saved.Data["agree"].Should().Be(true);
        saved.Data["topic"].Should().Be("a");
        saved.Meta.Ip.Should().Be("1.1.1.8");
        saved.Meta.UserAgent.Should().Be("agent");
        saved.Meta.Referer.Should().Be("ref");
    }

    [Fact]
    public async Task ShouldDropSelectValue_WhenOptionNotAllowed()
    {
        var form = CreateForm(new FormField
        {
            Key = "topic", Label = "Topic", Type = "select", Options = new List<string> { "a", "b" }
        });
        A.CallTo(() => _forms.GetByIdAsync("form-1")).Returns(form);
        Submission? saved = null;
        A.CallTo(() => _submissions.CreateAsync(A<Submission>._))
            .Invokes((Submission s) => saved = s).Returns(new Submission());

        await _sut.SubmitAsync("form-1", new Dictionary<string, object> { ["topic"] = "hacked" }, "1.1.1.9", null, null);

        saved!.Data.Should().NotContainKey("topic");
    }

    [Fact]
    public async Task ShouldSetPageId_WhenBodyContainsValidObjectId()
    {
        A.CallTo(() => _forms.GetByIdAsync("form-1")).Returns(CreateForm());
        Submission? saved = null;
        A.CallTo(() => _submissions.CreateAsync(A<Submission>._))
            .Invokes((Submission s) => saved = s).Returns(new Submission());
        var body = new Dictionary<string, object>
        {
            ["name"] = "John",
            ["_pageId"] = "507f1f77bcf86cd799439011"
        };

        await _sut.SubmitAsync("form-1", body, "1.1.1.10", null, null);

        saved!.PageId.Should().Be("507f1f77bcf86cd799439011");
    }

    [Fact]
    public async Task ShouldLeavePageIdNull_WhenBodyContainsInvalidObjectId()
    {
        A.CallTo(() => _forms.GetByIdAsync("form-1")).Returns(CreateForm());
        Submission? saved = null;
        A.CallTo(() => _submissions.CreateAsync(A<Submission>._))
            .Invokes((Submission s) => saved = s).Returns(new Submission());
        var body = new Dictionary<string, object>
        {
            ["name"] = "John",
            ["_pageId"] = "not-an-object-id"
        };

        await _sut.SubmitAsync("form-1", body, "1.1.1.11", null, null);

        saved!.PageId.Should().BeNull();
    }

    [Fact]
    public async Task ShouldThrow_WhenRateLimitExceeded()
    {
        A.CallTo(() => _forms.GetByIdAsync("form-1")).Returns(CreateForm());
        var body = new Dictionary<string, object> { ["name"] = "John" };

        await _sut.SubmitAsync("form-1", body, "9.9.9.9", null, null);
        await _sut.SubmitAsync("form-1", body, "9.9.9.9", null, null);
        await _sut.SubmitAsync("form-1", body, "9.9.9.9", null, null);

        var ex = await ThrowAsync(() => _sut.SubmitAsync("form-1", body, "9.9.9.9", null, null));

        ex.Code.Should().Be("rate_limited");
        ex.StatusCode.Should().Be(429);
    }

    [Theory]
    [InlineData("ru-RU, en-US;q=0.8", "Название формы обязательно")]
    [InlineData("en-US, ru-RU;q=0.8", "Form name is required")]
    public async Task ShouldLocalizeError_WhenFormConfigurationIsInvalid(string acceptLanguage, string expectedMessage)
    {
        var sut = CreateSut(TestLanguage.For(acceptLanguage));
        var request = new FormFullDto("", "", DateTime.UtcNow, new List<FormFieldDto>(), "", "", null, null);

        var ex = await ThrowAsync(() => sut.CreateAsync("user", request));

        ex.Code.Should().Be("invalid_form");
        ex.Message.Should().Be(expectedMessage);
    }
}
