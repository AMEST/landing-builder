namespace LandingBuilder.Shared.DTOs;

public record FormWriteDto(string Name, List<FormFieldDto> Fields, string SubmitLabel, string SuccessMessage, FormNotificationsDto? Notifications = null, AntiSpamDto? AntiSpam = null);
