using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;
using LandingBuilder.Core.Services;
using LandingBuilder.Api.Mappers;
using LandingBuilder.Shared.DTOs;

namespace LandingBuilder.Api.Services;

public class VirtualHostsAppService : IVirtualHostsAppService
{
    private readonly IVirtualHostRepository _hosts;
    private readonly IPageRepository _pages;

    public VirtualHostsAppService(IVirtualHostRepository hosts, IPageRepository pages)
    {
        _hosts = hosts;
        _pages = pages;
    }

    public async Task<List<VirtualHostDto>> ListAsync(string userId)
    {
        var hosts = await _hosts.GetAllAsync();
        var pages = await _pages.GetAllAsync();

        return hosts.Select(h => h.ToDto(pages.Count(p => p.Domain == h.Domain)))
            .ToList();
    }

    public async Task<VirtualHostDto?> GetAsync(string userId, string id)
    {
        var host = await _hosts.GetByIdAsync(id);
        if (host is null) return null;

        return host.ToDto(await _hosts.CountBoundPagesAsync(host.Domain));
    }

    public async Task<VirtualHostDto> CreateAsync(string userId, CreateVirtualHostRequest request)
    {
        var normalized = VirtualHostValidator.Normalize(request.Domain);
        if (normalized is null || !VirtualHostValidator.IsValid(request.Domain))
            throw new DomainValidationException("invalid_domain",
                "Домен должен быть валидным hostname (без scheme, порта, пути и IP-адресов)");

        var domain = normalized!;
        if (await _hosts.DomainExistsAsync(domain))
            throw new DomainValidationException("domain_exists", "Такой домен уже добавлен", 409);

        var host = new VirtualHost { Domain = domain };
        await _hosts.CreateAsync(host);
        return host.ToDto(0);
    }

    public async Task<bool> DeleteAsync(string userId, string id)
    {
        var host = await _hosts.GetByIdAsync(id);
        if (host is null) return false;

        var bound = await _hosts.CountBoundPagesAsync(host.Domain);
        if (bound > 0)
            throw new DomainValidationException("virtual_host_in_use",
                $"К домену {host.Domain} привязано {bound} страниц — сначала перенесите их в другую зону", 409);

        return await _hosts.DeleteAsync(id);
    }
}