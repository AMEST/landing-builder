using System.Text.RegularExpressions;
using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;
using MongoDB.Bson;
using MongoDB.Driver;

namespace LandingBuilder.Data.Repositories;

public class UserRepository : IUserRepository
{
    private readonly IMongoCollection<User> _users;
    private readonly IMongoCollection<BsonDocument> _documents;

    public UserRepository(IMongoDatabase database)
    {
        _users = database.GetCollection<User>("users");
        _documents = database.GetCollection<BsonDocument>("users");
    }

    public async Task InitializeAsync(string? protectedAdminId = null)
    {
        var documents = await _documents.Find(FilterDefinition<BsonDocument>.Empty).ToListAsync();
        var logins = new Dictionary<string, BsonValue>(StringComparer.Ordinal);
        foreach (var document in documents)
        {
            var login = document.GetValue("login", "").AsString.Trim().ToLowerInvariant();
            if (login.Length == 0)
                throw new InvalidOperationException($"User {document["_id"]} has an empty login. Resolve it before startup.");
            if (logins.TryGetValue(login, out var previousId))
                throw new InvalidOperationException($"Normalized login collision between user IDs {previousId} and {document["_id"]}. Resolve it before startup.");
            logins.Add(login, document["_id"]);
            var role = document.GetValue("role", "").AsString;
            if (!UserRoles.All.Contains(role) && role != "superadmin")
                throw new InvalidOperationException("User migration encountered an unknown role. Resolve it before startup.");
        }

        var protectedUsers = documents.Where(d => d.GetValue("isProtected", false).AsBoolean).ToList();
        if (protectedUsers.Count > 1)
            throw new InvalidOperationException("More than one protected administrator exists.");
        var protectedUser = protectedUsers.SingleOrDefault();
        if (protectedUser is not null && !string.IsNullOrWhiteSpace(protectedAdminId)
            && protectedUser["_id"].ToString() != protectedAdminId)
            throw new InvalidOperationException("The protected administrator cannot be reassigned.");

        if (documents.Count > 0 && protectedUser is null)
        {
            if (!string.IsNullOrWhiteSpace(protectedAdminId))
                protectedUser = documents.SingleOrDefault(d => d["_id"].ToString() == protectedAdminId);
            else
            {
                var legacyAdmins = documents.Where(d => d.GetValue("role", "").AsString == "superadmin").ToList();
                if (legacyAdmins.Count == 1) protectedUser = legacyAdmins[0];
            }
            if (protectedUser is null)
                throw new InvalidOperationException("Set AdminSeed:ProtectedAdminId to identify the original administrator for migration.");
        }
        if (protectedUser is not null
            && ((!protectedUser.GetValue("isActive", true).AsBoolean)
                || (protectedUser.GetValue("role", "").AsString is not ("admin" or "superadmin"))))
            throw new InvalidOperationException("The protected administrator must be active and have an administrator role.");

        foreach (var document in documents)
        {
            var id = Builders<BsonDocument>.Filter.Eq("_id", document["_id"]);
            await _documents.UpdateOneAsync(id,
                Builders<BsonDocument>.Update.Set("normalizedLogin", document["login"].AsString.Trim().ToLowerInvariant()));
            // Existence filters prevent another startup from resetting versions after a concurrent write.
            foreach (var (field, value) in new (string, BsonValue)[]
                     { ("revision", 1L), ("securityVersion", 1L), ("isProtected", false), ("isActive", true),
                         ("updatedAt", document.GetValue("createdAt", new BsonDateTime(DateTime.UtcNow))) })
                await _documents.UpdateOneAsync(id & Builders<BsonDocument>.Filter.Exists(field, false),
                    Builders<BsonDocument>.Update.Set(field, value));
        }

        await _users.Indexes.CreateManyAsync(new[]
        {
            new CreateIndexModel<User>(Builders<User>.IndexKeys.Ascending(u => u.NormalizedLogin),
                new CreateIndexOptions { Unique = true, Name = "uq_users_normalized_login" }),
            new CreateIndexModel<User>(Builders<User>.IndexKeys.Ascending(u => u.IsProtected),
                new CreateIndexOptions<User>
                {
                    Unique = true, Name = "uq_users_protected",
                    PartialFilterExpression = Builders<User>.Filter.Eq(u => u.IsProtected, true)
                })
        });
        if (protectedUser is not null)
            await _documents.UpdateOneAsync(
                Builders<BsonDocument>.Filter.Eq("_id", protectedUser["_id"]),
                Builders<BsonDocument>.Update.Set("isProtected", true));
        await _users.UpdateManyAsync(u => u.Role == "superadmin",
            Builders<User>.Update.Set(u => u.Role, UserRoles.Admin));
    }

    public async Task<User?> GetByLoginAsync(string login) =>
        await _users.Find(u => u.NormalizedLogin == login.Trim().ToLowerInvariant()).FirstOrDefaultAsync();

    public async Task<User?> GetByIdAsync(string id) =>
        ObjectId.TryParse(id, out _) ? await _users.Find(u => u.Id == id).FirstOrDefaultAsync() : null;

    public async Task<User?> GetProtectedAsync() =>
        await _users.Find(u => u.IsProtected).FirstOrDefaultAsync();

    public async Task<(List<User> Items, long Total)> ListAsync(string? search, string? role, int page, int pageSize)
    {
        var filter = Builders<User>.Filter.Empty;
        if (!string.IsNullOrWhiteSpace(search))
            filter &= Builders<User>.Filter.Regex(u => u.NormalizedLogin,
                new BsonRegularExpression(Regex.Escape(search.Trim().ToLowerInvariant())));
        if (role is not null) filter &= Builders<User>.Filter.Eq(u => u.Role, role);
        var total = await _users.CountDocumentsAsync(filter);
        var items = await _users.Find(filter).SortBy(u => u.NormalizedLogin).ThenBy(u => u.Id)
            .Skip((page - 1) * pageSize).Limit(pageSize).ToListAsync();
        return (items, total);
    }

    public async Task<User?> CreateAsync(User user)
    {
        try
        {
            await _users.InsertOneAsync(user);
            return user;
        }
        catch (MongoWriteException exception) when (exception.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
            return null;
        }
    }

    public async Task<bool> TouchLastLoginAsync(string id, long securityVersion, DateTime timestamp)
    {
        var result = await _users.UpdateOneAsync(
            u => u.Id == id && u.SecurityVersion == securityVersion && u.IsActive,
            Builders<User>.Update.Set(u => u.LastLoginAt, timestamp));
        return result.MatchedCount == 1;
    }

    public async Task<User?> ChangeRoleAsync(string id, string role, long expectedRevision)
    {
        if (!UserRoles.All.Contains(role)) throw new ArgumentException("Unknown role.", nameof(role));
        var filter = Builders<User>.Filter.Where(u => u.Id == id && u.Revision == expectedRevision);
        if (role != UserRoles.Admin) filter &= Builders<User>.Filter.Ne(u => u.IsProtected, true);
        return await _users.FindOneAndUpdateAsync(filter,
            Builders<User>.Update.Set(u => u.Role, role).Set(u => u.UpdatedAt, DateTime.UtcNow)
                .Inc(u => u.Revision, 1).Inc(u => u.SecurityVersion, 1),
            new FindOneAndUpdateOptions<User> { ReturnDocument = ReturnDocument.After });
    }

    public async Task<User?> ChangePasswordAsync(string id, string passwordHash, long expectedRevision) =>
        await _users.FindOneAndUpdateAsync(Builders<User>.Filter.Where(u => u.Id == id && u.Revision == expectedRevision),
            Builders<User>.Update.Set(u => u.PasswordHash, passwordHash).Set(u => u.UpdatedAt, DateTime.UtcNow)
                .Inc(u => u.Revision, 1).Inc(u => u.SecurityVersion, 1),
            new FindOneAndUpdateOptions<User> { ReturnDocument = ReturnDocument.After });

    public async Task<bool> DeleteAsync(string id, long expectedRevision)
    {
        var result = await _users.DeleteOneAsync(u => u.Id == id && u.Revision == expectedRevision && !u.IsProtected);
        return result.DeletedCount == 1;
    }

    public async Task<bool> HasUsersAsync() => await _users.CountDocumentsAsync(_ => true) > 0;
}
