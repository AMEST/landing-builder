using LandingBuilder.Shared.DTOs;

namespace LandingBuilder.Api.Services;

public interface IPagesAppService
{
    Task<List<PageSummaryDto>> ListAsync(string userId);
    Task<PagedPagesDto> ListAsync(string userId, string? domain, string? status, string? search, int page, int pageSize);
    Task<List<PageDomainOptionDto>> DomainOptionsAsync(string userId);
    Task<PageDto?> GetAsync(string userId, string id);
    Task<PageSummaryDto> CreateAsync(string userId, CreatePageRequest request);
    Task<PageSummaryDto?> UpdateAsync(string userId, string id, UpdatePageRequest request);
    Task<PageSummaryDto?> PublishAsync(string userId, string id, long expectedRevision);
    Task<PageSummaryDto?> UnpublishAsync(string userId, string id, long expectedRevision);
    Task<PageSummaryDto?> SetHomeAsync(string userId, string id, long expectedRevision);
    Task<PageSummaryDto?> DuplicateAsync(string userId, string id, long expectedRevision);
    Task<PageSummaryDto?> ReplaceAsync(string userId, string id, ReplacePageRequest request);
    Task<bool> DeleteAsync(string userId, string id, long expectedRevision);
}
