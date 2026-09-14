namespace LandingBuilder.Shared.DTOs;

public record SiteSettingsDto(string? SiteTitle, string? Favicon, string? CustomCss, string? MetaDescription, string? OgImage, DateTime? UpdatedAt);