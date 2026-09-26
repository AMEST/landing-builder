using LandingBuilder.Shared.DTOs;

namespace LandingBuilder.Api.Services;

public interface ISpaMetaAppService
{
    Task<SpaMetaDto> GetForPathAsync(string host, string path);
}