using LandingBuilder.Shared.DTOs;

namespace LandingBuilder.Api.Services;

public interface IPublicPagesAppService
{
    Task<PageDto?> GetHomeAsync();
    Task<PageDto?> GetBySlugAsync(string slug);
    Task<PageDto?> PreviewAsync(string id);
}