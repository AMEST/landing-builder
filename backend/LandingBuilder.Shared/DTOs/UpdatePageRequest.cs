namespace LandingBuilder.Shared.DTOs;

public record UpdatePageRequest(string Title, string Slug, string Status, string? Domain, SeoDto? Seo, BlockDto Root, long ExpectedRevision = 0);
