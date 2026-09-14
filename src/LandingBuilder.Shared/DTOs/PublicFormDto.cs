namespace LandingBuilder.Shared.DTOs;

public record PublicFormDto(string Id, string Name, List<FormFieldDto> Fields, string SubmitLabel, string SuccessMessage);