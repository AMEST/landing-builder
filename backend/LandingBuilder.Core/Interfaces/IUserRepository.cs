using LandingBuilder.Core.Models;

namespace LandingBuilder.Core.Interfaces;

public interface IUserRepository
{
    Task InitializeAsync(string? protectedAdminId = null);
    Task<User?> GetByLoginAsync(string login);
    Task<User?> GetByIdAsync(string id);
    Task<User?> GetProtectedAsync();
    Task<(List<User> Items, long Total)> ListAsync(string? search, string? role, int page, int pageSize);
    Task<User?> CreateAsync(User user);
    Task<bool> TouchLastLoginAsync(string id, long securityVersion, DateTime timestamp);
    Task<User?> ChangeRoleAsync(string id, string role, long expectedRevision);
    Task<User?> ChangePasswordAsync(string id, string passwordHash, long expectedRevision);
    Task<bool> DeleteAsync(string id, long expectedRevision);
    Task<bool> HasUsersAsync();
}
