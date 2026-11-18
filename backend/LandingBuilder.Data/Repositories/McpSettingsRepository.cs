using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;
using MongoDB.Driver;

namespace LandingBuilder.Data.Repositories;

public class McpSettingsRepository(IMongoDatabase database) : IMcpSettingsRepository
{
    private readonly IMongoCollection<McpSettings> _settings = database.GetCollection<McpSettings>("mcpsettings");
    private static readonly FilterDefinition<McpSettings> Singleton = Builders<McpSettings>.Filter.Eq(s => s.Id, McpSettings.SingletonId);

    public async Task<McpSettings> GetAsync(CancellationToken cancellationToken = default) =>
        await _settings.Find(Singleton).FirstOrDefaultAsync(cancellationToken) ?? new McpSettings();

    public Task<McpSettings?> SetEnabledAsync(bool enabled, string userId, long expectedRevision) =>
        WriteAsync(Builders<McpSettings>.Update.Set(s => s.Enabled, enabled), userId, expectedRevision);

    public Task<McpSettings?> SetCredentialAsync(McpSettings credential, string userId, long expectedRevision)
    {
        var update = Builders<McpSettings>.Update;
        var fields = credential.TokenHash is null
            ? update.Unset(s => s.TokenHash).Unset(s => s.TokenId).Unset(s => s.OwnerUserId)
                .Unset(s => s.OwnerSecurityVersion).Unset(s => s.TokenCreatedAt)
            : update.Set(s => s.TokenHash, credential.TokenHash).Set(s => s.TokenId, credential.TokenId)
                .Set(s => s.OwnerUserId, credential.OwnerUserId)
                .Set(s => s.OwnerSecurityVersion, credential.OwnerSecurityVersion)
                .Set(s => s.TokenCreatedAt, credential.TokenCreatedAt);
        return WriteAsync(fields, userId, expectedRevision);
    }

    private async Task<McpSettings?> WriteAsync(UpdateDefinition<McpSettings> fields, string userId, long expectedRevision)
    {
        try
        {
            return await _settings.FindOneAndUpdateAsync(
                Singleton & Builders<McpSettings>.Filter.Eq(s => s.Revision, expectedRevision),
                fields.Inc(s => s.Revision, 1).Set(s => s.UpdatedBy, userId).Set(s => s.UpdatedAt, DateTime.UtcNow),
                new FindOneAndUpdateOptions<McpSettings>
                {
                    IsUpsert = expectedRevision == 0,
                    ReturnDocument = ReturnDocument.After
                });
        }
        catch (MongoCommandException ex) when (ex.Code == 11000)
        {
            return null;
        }
        catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
            return null;
        }
    }
}
