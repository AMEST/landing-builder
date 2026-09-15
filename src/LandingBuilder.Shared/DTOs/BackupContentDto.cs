namespace LandingBuilder.Shared.DTOs;

public record BackupContentDto(
    string SchemaVersion,
    DateTime ExportedAt,
    SiteSettingsDto? Settings,
    List<PageDto> Pages,
    List<FormFullDto> Forms,
    List<BackupSubmissionDto> Submissions);