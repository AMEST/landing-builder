using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;
using MongoDB.Driver;

namespace LandingBuilder.Data.Repositories;

public class PageRepository : IPageRepository
{
    private readonly IMongoCollection<Page> _pages;

    public PageRepository(IMongoDatabase database)
    {
        _pages = database.GetCollection<Page>("pages");
        
        var slugIndex = new CreateIndexModel<Page>(
            Builders<Page>.IndexKeys.Ascending(p => p.Slug),
            new CreateIndexOptions { Unique = true });
        var statusIndex = new CreateIndexModel<Page>(
            Builders<Page>.IndexKeys
                .Ascending(p => p.Status)
                .Descending(p => p.UpdatedAt));
        var homeIndex = new CreateIndexModel<Page>(
            Builders<Page>.IndexKeys.Ascending(p => p.IsHome),
            new CreateIndexOptions<Page>
            {
                Unique = true,
                PartialFilterExpression = Builders<Page>.Filter.Eq(p => p.IsHome, true)
            });
        _pages.Indexes.CreateMany(new[] { slugIndex, statusIndex, homeIndex });
    }

    public async Task<Page?> GetBySlugAsync(string slug) =>
        await _pages.Find(p => p.Slug == slug).FirstOrDefaultAsync();

    public async Task<Page?> GetByIdAsync(string id) =>
        await _pages.Find(p => p.Id == id).FirstOrDefaultAsync();

    public async Task<Page?> GetHomeAsync() =>
        await _pages.Find(p => p.IsHome).FirstOrDefaultAsync();

    public async Task<Page> SetHomeAsync(string id)
    {
        await _pages.UpdateManyAsync(
            Builders<Page>.Filter.Empty,
            Builders<Page>.Update.Set(p => p.IsHome, false));
        await _pages.UpdateOneAsync(
            Builders<Page>.Filter.Eq(p => p.Id, id),
            Builders<Page>.Update.Set(p => p.IsHome, true));

        var updated = await GetByIdAsync(id);
        return updated ?? throw new InvalidOperationException($"Страница {id} не найдена после назначения главной");
    }

    public async Task<List<Page>> GetAllAsync() =>
        await _pages.Find(_ => true)
            .SortByDescending(p => p.UpdatedAt)
            .ToListAsync();

    public async Task<Page> CreateAsync(Page page)
    {
        await _pages.InsertOneAsync(page);
        return page;
    }

    public async Task<Page> UpdateAsync(Page page)
    {
        page.UpdatedAt = DateTime.UtcNow;
        await _pages.ReplaceOneAsync(p => p.Id == page.Id, page);
        return page;
    }

    public async Task<bool> DeleteAsync(string id)
    {
        var result = await _pages.DeleteOneAsync(p => p.Id == id);
        return result.DeletedCount > 0;
    }

    public async Task<bool> SlugExistsAsync(string slug) =>
        await _pages.CountDocumentsAsync(p => p.Slug == slug) > 0;

    public async Task DeleteAllAsync() =>
        await _pages.DeleteManyAsync(FilterDefinition<Page>.Empty);

    public async Task InsertManyAsync(IReadOnlyCollection<Page> pages)
    {
        if (pages.Count > 0)
            await _pages.InsertManyAsync(pages);
    }
}
