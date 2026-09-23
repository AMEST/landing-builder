namespace LandingBuilder.Shared.DTOs;

public record ReplacePageRequest
{
    public string TargetId { get; init; } = string.Empty;
}