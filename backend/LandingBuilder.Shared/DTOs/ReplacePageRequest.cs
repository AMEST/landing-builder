namespace LandingBuilder.Shared.DTOs;

public record ReplacePageRequest
{
    public long ExpectedRevision { get; init; }
    public long TargetExpectedRevision { get; init; }
    public string TargetId { get; init; } = string.Empty;
}