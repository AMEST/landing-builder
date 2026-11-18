namespace LandingBuilder.Shared.DTOs;

public record PageSummaryDto(string Id, string Slug, string Title, string? Domain, string Status, bool IsHome, DateTime CreatedAt, DateTime UpdatedAt, DateTime? PublishedAt, long Revision = 1);
