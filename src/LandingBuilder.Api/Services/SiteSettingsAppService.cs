using LandingBuilder.Core.Interfaces;
using LandingBuilder.Api.Mappers;
using LandingBuilder.Shared.DTOs;

namespace LandingBuilder.Api.Services;

public class SiteSettingsAppService : ISiteSettingsAppService
{
    private readonly ISiteSettingsRepository _settings;

    public SiteSettingsAppService(ISiteSettingsRepository settings)
    {
        _settings = settings;
    }

    public async Task<SiteSettingsDto> GetAsync(string userId)
    {
        var settings = await _settings.GetAsync();
        return settings?.ToDto() ?? new SiteSettingsDto(null, null, null, null, null, null);
    }

    public async Task<SiteSettingsDto> UpdateAsync(string userId, SiteSettingsDto dto)
    {
        var settings = await _settings.UpsertAsync(dto.ToEntity());
        return settings.ToDto();
    }

    public async Task<PublicSiteSettingsDto> GetPublicAsync()
    {
        var settings = await _settings.GetAsync();
        return settings?.ToPublicDto() ?? new PublicSiteSettingsDto(null, null, null);
    }
}