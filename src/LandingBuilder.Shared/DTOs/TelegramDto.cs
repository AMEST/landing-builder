namespace LandingBuilder.Shared.DTOs;

public record TelegramDto(bool Enabled, string ChatId, string? Template);