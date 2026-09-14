using LandingBuilder.Shared.DTOs;

namespace LandingBuilder.Api.Services;

public interface IFormsAppService
{
    // Admin
    Task<List<FormDto>> ListAsync(string userId);
    Task<FormFullDto?> GetAsync(string userId, string id);
    Task<FormFullDto> CreateAsync(string userId, FormFullDto request);
    Task<FormFullDto?> UpdateAsync(string userId, string id, FormFullDto request);
    Task<bool> DeleteAsync(string userId, string id);
    Task<PagedSubmissionsDto?> FormSubmissionsAsync(string userId, string id, int page, int pageSize, string? status);
    Task<CsvFileResult?> ExportFormCsvAsync(string userId, string id, string? status);

    // Public (контекст запроса передаётся аргументами)
    Task<PublicFormDto?> GetPublicAsync(string formId);
    Task<SubmitResultDto> SubmitAsync(
        string formId,
        Dictionary<string, object> body,
        string ip,
        string? userAgent,
        string? referer);
}