using LandingBuilder.Shared.DTOs;

namespace LandingBuilder.Api.Services;

public interface IVirtualHostsAppService
{
    Task<List<VirtualHostDto>> ListAsync(string userId);
    Task<VirtualHostDto?> GetAsync(string userId, string id);
    Task<VirtualHostDto> CreateAsync(string userId, CreateVirtualHostRequest request);
    Task<bool> DeleteAsync(string userId, string id);
}