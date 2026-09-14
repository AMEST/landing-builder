namespace LandingBuilder.Shared.DTOs;

public record FormFieldDto(string Key, string Label, string Type, bool Required, string? Placeholder, List<string>? Options, FieldValidationDto? Validation);