namespace LandingBuilder.Shared.DTOs;

public record PublicSiteSettingsDto(
    string? SiteTitle,
    string? Favicon,
    string? CustomCss,
    string? Language,
    bool AllowUnsafeHtml);