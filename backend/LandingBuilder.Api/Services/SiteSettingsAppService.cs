using LandingBuilder.Api.Authorization;
using LandingBuilder.Core.Interfaces;
using LandingBuilder.Api.Mappers;
using LandingBuilder.Core.Settings;
using LandingBuilder.Shared.DTOs;
using Microsoft.Extensions.Options;

namespace LandingBuilder.Api.Services;

public class SiteSettingsAppService : ISiteSettingsAppService
{
    private readonly IUserAccessAppService _access;
    private readonly ISiteSettingsRepository _settings;
    private readonly IOptions<SecurityOptions> _security;

    public SiteSettingsAppService(ISiteSettingsRepository settings, IOptions<SecurityOptions> security, IUserAccessAppService access)
    {
        _access = access;
        _settings = settings;
        _security = security;
    }

    public async Task<SiteSettingsDto> GetAsync(string userId)
    {
        await _access.EnsureAsync(userId, UserPermissions.Settings);
        var settings = await _settings.GetAsync();
        return settings?.ToDto() ?? new SiteSettingsDto(null, null, null, null, null, null, null);
    }

    public async Task<SiteSettingsDto> UpdateAsync(string userId, SiteSettingsDto dto)
    {
        await _access.EnsureAsync(userId, UserPermissions.Settings);
        var settings = await _settings.UpsertAsync(dto.ToEntity());
        return settings.ToDto();
    }

    public async Task<PublicSiteSettingsDto> GetPublicAsync()
    {
        var settings = await _settings.GetAsync();
        var dto = settings is null
            ? new PublicSiteSettingsDto(null, null, null, null, false)
            : new PublicSiteSettingsDto(settings.SiteTitle, settings.Favicon, settings.CustomCss, settings.Language, false);
        return dto with { AllowUnsafeHtml = _security.Value.AllowUnsafeHtml };
    }
}
