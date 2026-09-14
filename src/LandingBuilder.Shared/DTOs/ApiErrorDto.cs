namespace LandingBuilder.Shared.DTOs;

public record ApiErrorDto(string Type, string Title, int Status, string? Detail);