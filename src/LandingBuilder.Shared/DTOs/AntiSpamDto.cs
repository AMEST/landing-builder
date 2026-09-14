namespace LandingBuilder.Shared.DTOs;

public record AntiSpamDto(string? HoneypotField, int? MinSubmitTimeMs);