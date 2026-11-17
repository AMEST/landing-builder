using LandingBuilder.Shared.DTOs;

namespace LandingBuilder.Api.Services;

public interface IPublicPagesAppService
{
    Task<PageDto?> GetHomeAsync(string host);
    Task<PageDto?> GetBySlugAsync(string slug, string host);
    Task<PageDto?> PreviewAsync(string userId, string id);
}
