namespace LandingBuilder.Shared.DTOs;

public record PageSummaryDto(string Id, string Slug, string Title, string Status, bool IsHome, DateTime CreatedAt, DateTime UpdatedAt, DateTime? PublishedAt);