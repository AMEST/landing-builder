using LandingBuilder.Shared.DTOs;

namespace LandingBuilder.Api.Services;

public interface IBackupAppService
{
    Task<BackupFileResult> ExportContentAsync(string userId);
    Task<BackupSummaryDto> ImportContentAsync(string userId, byte[] content);
    Task<BackupFileResult> ExportMediaAsync(string userId);
    Task<BackupSummaryDto> ImportMediaAsync(string userId, byte[] zipContent);
}