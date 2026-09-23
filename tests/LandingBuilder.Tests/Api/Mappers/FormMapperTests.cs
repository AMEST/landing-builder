using LandingBuilder.Api.Mappers;
using LandingBuilder.Core.Models;
using LandingBuilder.Shared.DTOs;

namespace LandingBuilder.Tests.Api.Mappers;

public class FormMapperTests
{
    private static Form CreateForm() => new()
    {
        Id = "form-1",
        Name = "Contact",
        CreatedAt = new DateTime(2024, 5, 1, 0, 0, 0, DateTimeKind.Utc),
        SubmitLabel = "Send",
        SuccessMessage = "Thanks",
        Fields = new List<FormField>
        {
            new()
            {
                Key = "email",
                Label = "Email",
                Type = "email",
                Required = true,
                Placeholder = "you@example.com",
                Validation = new FieldValidation { MaxLength = 100 }
            },
            new()
            {
                Key = "topic",
                Label = "Topic",
                Type = "select",
                Options = new List<string> { "a", "b" }
            }
        },
        Notifications = new FormNotifications
        {
            Telegram = new TelegramConfig { Enabled = true, ChatId = "123", Template = "tpl" }
        },
        AntiSpam = new AntiSpamConfig { HoneypotField = "hp", MinSubmitTimeMs = 5000 }
    };

    private static FormFullDto CreateFullDto() => new(
        "form-1", "Contact", DateTime.UtcNow,
        new List<FormFieldDto>
        {
            new("email", "Email", "email", true, null, null, new FieldValidationDto(100))
        },
        "Send", "Thanks",
        new FormNotificationsDto(new TelegramDto(true, "123", "tpl")),
        new AntiSpamDto("hp", 5000));

    [Fact]
    public void ShouldMapForm_WhenMappingToDto()
    {
        var dto = CreateForm().ToDto();

        dto.Id.Should().Be("form-1");
        dto.Name.Should().Be("Contact");
        dto.Fields.Should().HaveCount(2);
        dto.Fields[0].Key.Should().Be("email");
        dto.Fields[1].Options.Should().Equal("a", "b");
        dto.SubmitLabel.Should().Be("Send");
        dto.SuccessMessage.Should().Be("Thanks");
    }

    [Fact]
    public void ShouldMapNotificationsAndAntiSpam_WhenMappingToFullDto()
    {
        var dto = CreateForm().ToFullDto();

        dto.Notifications!.Telegram!.ChatId.Should().Be("123");
        dto.AntiSpam!.HoneypotField.Should().Be("hp");
        dto.AntiSpam.MinSubmitTimeMs.Should().Be(5000);
        dto.Fields[0].Validation!.MaxLength.Should().Be(100);
    }

    [Fact]
    public void ShouldMapFieldsAndConfiguration_WhenMappingToForm()
    {
        var form = CreateFullDto().ToForm();

        form.Id.Should().Be("form-1");
        form.Fields.Should().HaveCount(1);
        form.Fields[0].Key.Should().Be("email");
        form.Fields[0].Validation!.MaxLength.Should().Be(100);
        form.Notifications!.Telegram!.Enabled.Should().BeTrue();
        form.AntiSpam!.HoneypotField.Should().Be("hp");
        form.AntiSpam.MinSubmitTimeMs.Should().Be(5000);
    }

    [Fact]
    public void ShouldKeepNulls_WhenNotificationsAndAntiSpamAreNull()
    {
        var dto = CreateFullDto() with { Notifications = null, AntiSpam = null };

        var form = dto.ToForm();

        form.Notifications.Should().BeNull();
        form.AntiSpam.Should().BeNull();
    }

    [Fact]
    public void ShouldApplyAntiSpamDefaults_WhenValuesMissing()
    {
        var dto = CreateFullDto() with { AntiSpam = new AntiSpamDto(null, null) };

        var form = dto.ToForm();

        form.AntiSpam!.HoneypotField.Should().Be("website");
        form.AntiSpam.MinSubmitTimeMs.Should().Be(2000);
    }

    [Fact]
    public void ShouldFallBackToDefaultHoneypot_WhenValueIsBlank()
    {
        var dto = CreateFullDto() with { AntiSpam = new AntiSpamDto("   ", 100) };

        var form = dto.ToForm();

        form.AntiSpam!.HoneypotField.Should().Be("website");
        form.AntiSpam.MinSubmitTimeMs.Should().Be(100);
    }

    [Fact]
    public void ShouldMapValidation_WhenMappingFieldDto()
    {
        var field = new FormFieldDto("k", "L", "text", false, "p", new List<string> { "x" }, new FieldValidationDto(10))
            .ToField();

        field.Key.Should().Be("k");
        field.Placeholder.Should().Be("p");
        field.Options.Should().Equal("x");
        field.Validation!.MaxLength.Should().Be(10);
    }

    [Fact]
    public void ShouldMapOnlyPublicFields_WhenMappingToPublicDto()
    {
        var dto = CreateForm().ToPublicDto("public-id");

        dto.Id.Should().Be("public-id");
        dto.Name.Should().Be("Contact");
        dto.Fields.Should().HaveCount(2);
        dto.SubmitLabel.Should().Be("Send");
        dto.SuccessMessage.Should().Be("Thanks");
    }
}