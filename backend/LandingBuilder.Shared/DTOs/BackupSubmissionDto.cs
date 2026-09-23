namespace LandingBuilder.Shared.DTOs;

public record BackupSubmissionDto(
    string Id,
    string FormId,
    string? PageId,
    Dictionary<string, object> Data,
    string Status,
    string Notes,
    string Ip,
    string UserAgent,
    string Referer,
    DateTime CreatedAt);