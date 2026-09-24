namespace LandingBuilder.Shared.DTOs;

public record CreatePageRequest(string Slug, string Title, string? Domain = null);