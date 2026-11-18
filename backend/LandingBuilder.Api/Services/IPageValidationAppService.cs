using LandingBuilder.Core.Models;
using LandingBuilder.Shared.DTOs;

namespace LandingBuilder.Api.Services;

public interface IPageValidationAppService
{
    Task<IReadOnlyDictionary<string, Dictionary<string, object>>> GetBlockDefaultsAsync(string userId);
    Task<List<PageValidationIssueDto>> ValidateAsync(string userId, Page page, bool requireCatalog = true);
}
