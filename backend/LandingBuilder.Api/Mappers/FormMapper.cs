using LandingBuilder.Core.Models;
using LandingBuilder.Shared.DTOs;
using Riok.Mapperly.Abstractions;

namespace LandingBuilder.Api.Mappers;

[Mapper]
public static partial class FormMapper
{
    public static SubmissionFormOptionDto ToSubmissionOption(this Form form) => new(
        form.Id, form.Name, form.Fields.Select(f => new SubmissionFieldOptionDto(f.Key, f.Label)).ToList());

    public static partial FormDto ToDto(this Form form);
    public static partial FormFullDto ToFullDto(this Form form);
    public static partial FormFieldDto ToFieldDto(this FormField field);
    public static partial FormField ToField(this FormFieldDto field);

    public static Form ToForm(this FormFullDto dto) => new()
    {
        Id = dto.Id,
        Name = dto.Name,
        CreatedAt = dto.CreatedAt,
        Fields = dto.Fields.Select(ToField).ToList(),
        SubmitLabel = dto.SubmitLabel,
        SuccessMessage = dto.SuccessMessage,
        Notifications = dto.Notifications is null ? null : new FormNotifications
        {
            Telegram = dto.Notifications.Telegram is null ? null : new TelegramConfig
            {
                Enabled = dto.Notifications.Telegram.Enabled,
                ChatId = dto.Notifications.Telegram.ChatId,
                Template = dto.Notifications.Telegram.Template ?? string.Empty
            }
        },
        AntiSpam = dto.AntiSpam is null ? null : new AntiSpamConfig
        {
            HoneypotField = string.IsNullOrWhiteSpace(dto.AntiSpam.HoneypotField) ? "website" : dto.AntiSpam.HoneypotField,
            MinSubmitTimeMs = dto.AntiSpam.MinSubmitTimeMs ?? 2000
        }
    };

    public static PublicFormDto ToPublicDto(this Form form, string formId) => new(
        formId,
        form.Name,
        form.Fields.Select(ToFieldDto).ToList(),
        form.SubmitLabel,
        form.SuccessMessage);
}
