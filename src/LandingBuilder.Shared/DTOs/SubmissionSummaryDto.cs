namespace LandingBuilder.Shared.DTOs;

public record SubmissionSummaryDto
{
    public string Id { get; init; } = string.Empty;
    public string FormId { get; init; } = string.Empty;
    public string? PageId { get; init; }
    public Dictionary<string, object> Data { get; init; } = new();
    public string Status { get; init; } = string.Empty;
    public string Notes { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
}