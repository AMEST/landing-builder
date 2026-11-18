using LandingBuilder.Shared.DTOs;

namespace LandingBuilder.Api.Services;

public interface IPageEditingAppService
{
    Task<PageOutlineDto?> GetOutlineAsync(string userId, string pageId);
    Task<BlockDto?> GetBlockAsync(string userId, string pageId, string blockId);
    Task<List<PageValidationIssueDto>?> ValidateAsync(string userId, string pageId);
    Task<PagePatchResultDto?> PatchAsync(string userId, string pageId, long expectedRevision, IReadOnlyList<PagePatchOperationDto> operations);
    Task<PageSummaryDto?> UpdateMetadataAsync(string userId, string pageId, long expectedRevision, string? title, string? slug, string? domain, bool clearDomain, SeoDto? seo, bool clearSeo);
}
