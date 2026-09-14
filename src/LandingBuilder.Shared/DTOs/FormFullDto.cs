namespace LandingBuilder.Shared.DTOs;

public record FormFullDto(string Id, string Name, DateTime CreatedAt, List<FormFieldDto> Fields, string SubmitLabel, string SuccessMessage, FormNotificationsDto? Notifications, AntiSpamDto? AntiSpam);