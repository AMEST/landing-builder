namespace LandingBuilder.Shared.DTOs;

public record SiteSettingsDto(
    string? SiteTitle,
    string? Favicon,
    string? CustomCss,
    string? MetaDescription,
    string? OgImage,
    string? Language,
    DateTime? UpdatedAt);