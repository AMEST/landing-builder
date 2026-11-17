using LandingBuilder.Api.Authorization;
using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;
using LandingBuilder.Core.Services;
using LandingBuilder.Api.Mappers;
using LandingBuilder.Shared.DTOs;

namespace LandingBuilder.Api.Services;

public class VirtualHostsAppService : IVirtualHostsAppService
{
    private readonly IUserAccessAppService _access;
    private readonly IVirtualHostRepository _hosts;
    private readonly IPageRepository _pages;
    private readonly IPreferredLanguageService _language;

    public VirtualHostsAppService(IVirtualHostRepository hosts, IPageRepository pages, IPreferredLanguageService language, IUserAccessAppService access)
    {
        _access = access;
        _hosts = hosts;
        _pages = pages;
        _language = language;
    }

    public async Task<List<VirtualHostDto>> ListAsync(string userId)
    {
        await _access.EnsureAsync(userId, UserPermissions.Domains);
        var hosts = await _hosts.GetAllAsync();
        var pages = await _pages.GetAllAsync();

        return hosts.Select(h => h.ToDto(pages.Count(p => p.Domain == h.Domain)))
            .ToList();
    }

    public async Task<VirtualHostDto?> GetAsync(string userId, string id)
    {
        await _access.EnsureAsync(userId, UserPermissions.Domains);
        var host = await _hosts.GetByIdAsync(id);
        if (host is null) return null;

        return host.ToDto(await _hosts.CountBoundPagesAsync(host.Domain));
    }

    public async Task<VirtualHostDto> CreateAsync(string userId, CreateVirtualHostRequest request)
    {
        await _access.EnsureAsync(userId, UserPermissions.Domains);
        var normalized = VirtualHostValidator.Normalize(request.Domain);
        if (normalized is null || !VirtualHostValidator.IsValid(request.Domain))
            throw new DomainValidationException("invalid_domain",
                _language.Text("Домен должен быть валидным hostname без схемы, порта, пути и IP-адреса", "Domain must be a valid hostname without a scheme, port, path, or IP address"));

        var domain = normalized!;
        if (await _hosts.DomainExistsAsync(domain))
            throw new DomainValidationException("domain_exists", _language.Text("Такой домен уже добавлен", "This domain has already been added"), 409);

        var host = new VirtualHost { Domain = domain };
        await _hosts.CreateAsync(host);
        return host.ToDto(0);
    }

    public async Task<bool> DeleteAsync(string userId, string id)
    {
        await _access.EnsureAsync(userId, UserPermissions.Domains);
        var host = await _hosts.GetByIdAsync(id);
        if (host is null) return false;

        var bound = await _hosts.CountBoundPagesAsync(host.Domain);
        if (bound > 0)
            throw new DomainValidationException("virtual_host_in_use",
                _language.Text($"К домену {host.Domain} привязано {bound} страниц — сначала перенесите их в другую зону", $"Domain {host.Domain} is assigned to {bound} page(s); move them to another zone first"), 409);

        return await _hosts.DeleteAsync(id);
    }
}
