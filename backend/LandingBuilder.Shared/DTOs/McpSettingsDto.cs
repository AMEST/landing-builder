namespace LandingBuilder.Shared.DTOs;

public record McpSettingsDto(bool Enabled, bool HasToken, string? OwnerUserId, string? OwnerLogin, DateTime? TokenCreatedAt, long Revision);
