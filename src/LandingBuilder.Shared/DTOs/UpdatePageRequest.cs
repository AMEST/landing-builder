namespace LandingBuilder.Shared.DTOs;

public record UpdatePageRequest(string Title, string Slug, string Status, SeoDto? Seo, BlockDto Root);