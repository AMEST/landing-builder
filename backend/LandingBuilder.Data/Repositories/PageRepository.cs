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

        // Миграция старых индексов: глобальная уникальность slug и единая главная
        // заменяются на пер-доменные (domain:null = default-зона).
        TryDropIndex("slug_1");
        TryDropIndex("isHome_1");

        var slugDomainIndex = new CreateIndexModel<Page>(
            Builders<Page>.IndexKeys
                .Ascending(p => p.Domain)
                .Ascending(p => p.Slug),
            new CreateIndexOptions { Unique = true });
        var statusIndex = new CreateIndexModel<Page>(
            Builders<Page>.IndexKeys
                .Ascending(p => p.Status)
                .Descending(p => p.UpdatedAt));
        var homeDomainIndex = new CreateIndexModel<Page>(
            Builders<Page>.IndexKeys
                .Ascending(p => p.Domain)
                .Ascending(p => p.IsHome),
            new CreateIndexOptions<Page>
            {
                Unique = true,
                PartialFilterExpression = Builders<Page>.Filter.Eq(p => p.IsHome, true)
            });
        var domainStatusIndex = new CreateIndexModel<Page>(
            Builders<Page>.IndexKeys
                .Ascending(p => p.Domain)
                .Ascending(p => p.Status)
                .Descending(p => p.UpdatedAt));
        _pages.Indexes.CreateMany(new[] { slugDomainIndex, statusIndex, homeDomainIndex, domainStatusIndex });
    }

    private void TryDropIndex(string name)
    {
        foreach (var index in _pages.Indexes.List().ToEnumerable())
        {
            var indexName = index["name"].AsString;
            if (indexName == name)
            {
                _pages.Indexes.DropOne(name);
                return;
            }
        }
    }

    public async Task<Page?> GetBySlugAsync(string slug, string? domain) =>
        await _pages.Find(p => p.Slug == slug && p.Domain == Zone(domain)).FirstOrDefaultAsync();

    public async Task<Page?> GetByIdAsync(string id) =>
        await _pages.Find(p => p.Id == id).FirstOrDefaultAsync();

    public async Task<Page?> GetHomeAsync(string? domain) =>
        await _pages.Find(p => p.IsHome && p.Domain == Zone(domain)).FirstOrDefaultAsync();

    public async Task<Page> SetHomeAsync(string id, string? domain)
    {
        var zone = Zone(domain);
        await _pages.UpdateManyAsync(
            Builders<Page>.Filter.Eq(p => p.Domain, zone),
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

    public async Task<List<Page>> GetByDomainAsync(string? domain) =>
        await _pages.Find(p => p.Domain == Zone(domain))
            .SortByDescending(p => p.UpdatedAt)
            .ToListAsync();

    public async Task<Page> CreateAsync(Page page)
    {
        page.Domain = Zone(page.Domain);
        await _pages.InsertOneAsync(page);
        return page;
    }

    public async Task<Page> UpdateAsync(Page page)
    {
        page.UpdatedAt = DateTime.UtcNow;
        page.Domain = Zone(page.Domain);
        await _pages.ReplaceOneAsync(p => p.Id == page.Id, page);
        return page;
    }

    public async Task<bool> DeleteAsync(string id)
    {
        var result = await _pages.DeleteOneAsync(p => p.Id == id);
        return result.DeletedCount > 0;
    }

    public async Task<bool> SlugExistsAsync(string slug, string? domain) =>
        await _pages.CountDocumentsAsync(p => p.Slug == slug && p.Domain == Zone(domain)) > 0;

    public async Task DeleteAllAsync() =>
        await _pages.DeleteManyAsync(FilterDefinition<Page>.Empty);

    public async Task InsertManyAsync(IReadOnlyCollection<Page> pages)
    {
        if (pages.Count == 0)
            return;

        foreach (var page in pages)
            page.Domain = Zone(page.Domain);
        await _pages.InsertManyAsync(pages);
    }

    /// Каноническая зона: null/пусто/пробелы = default-зона. Пустая строка никогда
    /// не персистится и не используется в фильтрах — иначе документы default-зоны
    /// (без поля domain) были бы невидимы для запроса по "".
    private static string? Zone(string? domain) =>
        string.IsNullOrWhiteSpace(domain) ? null : domain;
}