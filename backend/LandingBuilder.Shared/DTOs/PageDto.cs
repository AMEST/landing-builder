namespace LandingBuilder.Shared.DTOs;

public record PageDto(string Id, string Slug, string Title, string Status, bool IsHome, DateTime CreatedAt, DateTime UpdatedAt, DateTime? PublishedAt, SeoDto? Seo, BlockDto Root);