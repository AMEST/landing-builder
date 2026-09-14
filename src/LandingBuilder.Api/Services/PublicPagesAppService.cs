using LandingBuilder.Core.Interfaces;
using LandingBuilder.Api.Mappers;
using LandingBuilder.Shared.DTOs;

namespace LandingBuilder.Api.Services;

public class PublicPagesAppService : IPublicPagesAppService
{
    private readonly IPageRepository _pages;

    public PublicPagesAppService(IPageRepository pages)
    {
        _pages = pages;
    }

    public async Task<PageDto?> GetHomeAsync()
    {
        var page = await _pages.GetHomeAsync();
        return page is not null && page.Status == "published" ? page.ToDto() : null;
    }

    public async Task<PageDto?> GetBySlugAsync(string slug)
    {
        var page = await _pages.GetBySlugAsync(slug);
        return page is not null && page.Status == "published" ? page.ToDto() : null;
    }

    public async Task<PageDto?> PreviewAsync(string id)
    {
        var page = await _pages.GetByIdAsync(id);
        return page?.ToDto();
    }
}