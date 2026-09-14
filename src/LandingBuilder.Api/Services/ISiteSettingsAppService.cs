using LandingBuilder.Shared.DTOs;

namespace LandingBuilder.Api.Services;

public interface ISiteSettingsAppService
{
    Task<SiteSettingsDto> GetAsync(string userId);
    Task<SiteSettingsDto> UpdateAsync(string userId, SiteSettingsDto dto);
    Task<PublicSiteSettingsDto> GetPublicAsync();
}