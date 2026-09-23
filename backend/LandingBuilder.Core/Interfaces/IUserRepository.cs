using LandingBuilder.Core.Models;

namespace LandingBuilder.Core.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByLoginAsync(string login);
    Task<User?> GetByIdAsync(string id);
    Task<User> CreateAsync(User user);
    Task<User> UpdateAsync(User user);
    Task<bool> HasUsersAsync();
    Task<int> DeleteSuperadminsAsync();
}
