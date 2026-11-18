using LandingBuilder.Shared.DTOs;

namespace LandingBuilder.Api.Services;

public interface ISubmissionsAppService
{
    Task<List<SubmissionFormOptionDto>> FormOptionsAsync(string userId);
    Task<PagedSubmissionsDto> ListAsync(
        string userId, string? formId, string? status, DateTime? from, DateTime? to, int page, int pageSize);
    Task<SubmissionSummaryDto?> GetAsync(string userId, string id);
    Task<CsvFileResult> ExportCsvAsync(string userId, string? formId, string? status, DateTime? from = null, DateTime? to = null);
    Task<SubmissionSummaryDto?> PatchAsync(string userId, string id, SubmissionPatchRequest request);
    Task<bool> DeleteAsync(string userId, string id);
}
