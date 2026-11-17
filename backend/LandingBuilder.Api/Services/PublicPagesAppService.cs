using LandingBuilder.Api.Authorization;
using LandingBuilder.Core.Interfaces;
using LandingBuilder.Api.Mappers;
using LandingBuilder.Core.Services;
using LandingBuilder.Shared.DTOs;

namespace LandingBuilder.Api.Services;

public class PublicPagesAppService : IPublicPagesAppService
{
    private readonly IUserAccessAppService _access;
    private readonly IPageRepository _pages;
    private readonly IVirtualHostRepository _virtualHosts;

    public PublicPagesAppService(IPageRepository pages, IVirtualHostRepository virtualHosts, IUserAccessAppService access)
    {
        _access = access;
        _pages = pages;
        _virtualHosts = virtualHosts;
    }

    public async Task<PageDto?> GetHomeAsync(string host)
    {
        var domain = await ResolveZoneAsync(host);
        var page = await _pages.GetHomeAsync(domain);
        return page is not null && page.Status == "published" ? page.ToDto() : null;
    }

    public async Task<PageDto?> GetBySlugAsync(string slug, string host)
    {
        var domain = await ResolveZoneAsync(host);
        var page = await _pages.GetBySlugAsync(slug, domain);
        return page is not null && page.Status == "published" ? page.ToDto() : null;
    }

    public async Task<PageDto?> PreviewAsync(string userId, string id)
    {
        await _access.EnsureAsync(userId, UserPermissions.Pages);
        var page = await _pages.GetByIdAsync(id);
        return page?.ToDto();
    }

    /// Определяет зону по Host-заголовку: известный virtual host → его домен,
    /// иначе null (default-зона, fallback для любых незарегистрированных хостов).
    private async Task<string?> ResolveZoneAsync(string? host)
    {
        var normalized = VirtualHostValidator.Normalize(host);
        if (normalized is null)
            return null;

        var known = await _virtualHosts.GetByDomainAsync(normalized);
        return known is null ? null : known.Domain;
    }
}
