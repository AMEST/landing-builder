namespace LandingBuilder.Shared.DTOs;

public record PageValidationIssueDto(string Code, string? BlockId, string Path, string Message);
