using LandingBuilder.Shared.DTOs;

namespace LandingBuilder.Api.Services;

public interface IUsersAppService
{
    Task<PagedUsersDto> ListAsync(string userId, string? search, string? role, int page, int pageSize);
    Task<UserDto?> GetAsync(string userId, string id);
    Task<UserDto> CreateAsync(string userId, CreateUserRequest request);
    Task<UserDto?> ChangeRoleAsync(string userId, string id, ChangeUserRoleRequest request);
    Task<bool> SetPasswordAsync(string userId, string id, SetUserPasswordRequest request);
    Task<bool> DeleteAsync(string userId, string id, long expectedRevision);
}
