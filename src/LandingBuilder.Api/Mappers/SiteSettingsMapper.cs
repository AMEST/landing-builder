using LandingBuilder.Core.Models;
using LandingBuilder.Shared.DTOs;
using Riok.Mapperly.Abstractions;

namespace LandingBuilder.Api.Mappers;

[Mapper]
public static partial class SiteSettingsMapper
{
    public static partial SiteSettingsDto ToDto(this SiteSettings settings);
    public static partial SiteSettings ToEntity(this SiteSettingsDto dto);
    public static partial PublicSiteSettingsDto ToPublicDto(this SiteSettings settings);
}