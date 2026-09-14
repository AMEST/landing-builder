using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;
using MongoDB.Driver;

namespace LandingBuilder.Data.Repositories;

public class SiteSettingsRepository : ISiteSettingsRepository
{
    private readonly IMongoCollection<SiteSettings> _settings;
    private const string SingletonId = "site";

    public SiteSettingsRepository(IMongoDatabase database)
    {
        _settings = database.GetCollection<SiteSettings>("settings");
    }

    public async Task<SiteSettings?> GetAsync() =>
        await _settings.Find(s => s.Id == SingletonId).FirstOrDefaultAsync();

    public async Task<SiteSettings> UpsertAsync(SiteSettings settings)
    {
        settings.Id = SingletonId;
        settings.UpdatedAt = DateTime.UtcNow;
        await _settings.ReplaceOneAsync(
            s => s.Id == SingletonId,
            settings,
            new ReplaceOptions { IsUpsert = true });
        return settings;
    }
}