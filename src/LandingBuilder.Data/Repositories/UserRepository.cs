using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;
using MongoDB.Driver;

namespace LandingBuilder.Data.Repositories;

public class UserRepository : IUserRepository
{
    private readonly IMongoCollection<User> _users;

    public UserRepository(IMongoDatabase database)
    {
        _users = database.GetCollection<User>("users");
    }

    public async Task<User?> GetByLoginAsync(string login) =>
        await _users.Find(u => u.Login == login).FirstOrDefaultAsync();

    public async Task<User?> GetByIdAsync(string id) =>
        await _users.Find(u => u.Id == id).FirstOrDefaultAsync();

    public async Task<User> CreateAsync(User user)
    {
        await _users.InsertOneAsync(user);
        return user;
    }

    public async Task<User> UpdateAsync(User user)
    {
        await _users.ReplaceOneAsync(u => u.Id == user.Id, user);
        return user;
    }

    public async Task<bool> HasUsersAsync() =>
        await _users.CountDocumentsAsync(_ => true) > 0;

    public async Task<int> DeleteSuperadminsAsync()
    {
        var result = await _users.DeleteManyAsync(u => u.Role == "superadmin");
        return (int)result.DeletedCount;
    }
}
