namespace LandingBuilder.Shared.DTOs;

public record FormDto(string Id, string Name, DateTime CreatedAt, List<FormFieldDto> Fields, string SubmitLabel, string SuccessMessage);