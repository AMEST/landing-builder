using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;
using MongoDB.Bson;
using MongoDB.Driver;
using System.Text.RegularExpressions;

namespace LandingBuilder.Data.Repositories;

public class PageRepository : IPageRepository
{
    private readonly IMongoCollection<Page> _pages;
    private readonly IMongoCollection<BsonDocument> _counters;

    public PageRepository(IMongoDatabase database)
    {
        _pages = database.GetCollection<Page>("pages");
        _counters = database.GetCollection<BsonDocument>("counters");
    }

    public async Task InitializeAsync()
    {

        // Миграция старых индексов: глобальная уникальность slug и единая главная
        // заменяются на пер-доменные (domain:null = default-зона).
        await TryDropIndexAsync("slug_1");
        await TryDropIndexAsync("isHome_1");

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
        await _pages.Indexes.CreateManyAsync(new[] { slugDomainIndex, statusIndex, homeDomainIndex, domainStatusIndex });
        await _pages.UpdateManyAsync(Builders<Page>.Filter.Exists(p => p.Revision, false),
            Builders<Page>.Update.Set(p => p.Revision, 1));
    }

    private async Task TryDropIndexAsync(string name)
    {
        try { await _pages.Indexes.DropOneAsync(name); }
        catch (MongoCommandException ex) when (ex.Code is 26 or 27) { }
    }

    public async Task<Page?> GetBySlugAsync(string slug, string? domain) =>
        await _pages.Find(p => p.Slug == slug && p.Domain == Zone(domain)).FirstOrDefaultAsync();

    public async Task<Page?> GetByIdAsync(string id) =>
        ObjectId.TryParse(id, out _) ? await _pages.Find(p => p.Id == id).FirstOrDefaultAsync() : null;

    public async Task<Page?> GetHomeAsync(string? domain) =>
        await _pages.Find(p => p.IsHome && p.Domain == Zone(domain)).FirstOrDefaultAsync();

    public async Task<Page?> SetHomeAsync(Page page)
    {
        var former = await GetHomeAsync(page.Domain);
        if (former?.Id == page.Id) return await WriteHomeAsync(page, true);
        Page? demoted = null;
        if (former is not null)
        {
            demoted = await WriteHomeAsync(former, false);
            if (demoted is null) return null;
        }

        Page? promoted = null;
        try
        {
            promoted = await WriteHomeAsync(page, true);
            return promoted;
        }
        finally
        {
            if (promoted is null && demoted is not null && await GetHomeAsync(page.Domain) is null)
                await WriteHomeAsync(demoted, true);
        }
    }

    private async Task<Page?> WriteHomeAsync(Page page, bool isHome)
    {
        try
        {
            return await _pages.FindOneAndUpdateAsync(
                RevisionFilter(page.Id, page.Revision) & Builders<Page>.Filter.Eq(p => p.Domain, page.Domain),
                Builders<Page>.Update.Set(p => p.IsHome, isHome).Set(p => p.UpdatedAt, DateTime.UtcNow)
                    .Set(p => p.Revision, await ReserveRevisionsAsync(1)),
                new FindOneAndUpdateOptions<Page> { ReturnDocument = ReturnDocument.After });
        }
        catch (MongoCommandException ex) when (ex.Code == 11000) { return null; }
        catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey) { return null; }
    }

    public async Task<List<Page>> GetAllAsync() =>
        await _pages.Find(_ => true)
            .SortByDescending(p => p.UpdatedAt)
            .ToListAsync();

    public async Task<List<Page>> GetByDomainAsync(string? domain) =>
        await _pages.Find(p => p.Domain == Zone(domain))
            .SortByDescending(p => p.UpdatedAt)
            .ToListAsync();

    public async Task<(List<Page> Items, long Total)> ListAsync(
        bool filterDomain, string? domain, string? status, string? search, int page, int pageSize)
    {
        var filters = Builders<Page>.Filter;
        var filter = filters.Empty;
        if (filterDomain) filter &= filters.Eq(p => p.Domain, Zone(domain));
        if (status is not null) filter &= filters.Eq(p => p.Status, status);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = new BsonRegularExpression(Regex.Escape(search), "i");
            filter &= filters.Regex(p => p.Slug, pattern) | filters.Regex(p => p.Title, pattern);
        }
        var items = await _pages.Find(filter).SortByDescending(p => p.UpdatedAt).ThenBy(p => p.Id)
            .Skip((page - 1) * pageSize).Limit(pageSize)
            .Project<Page>(Builders<Page>.Projection.Exclude(p => p.Root)).ToListAsync();
        return (items, await _pages.CountDocumentsAsync(filter));
    }

    public async Task<Page> CreateAsync(Page page)
    {
        page.Domain = Zone(page.Domain);
        page.Revision = await ReserveRevisionsAsync(1);
        await _pages.InsertOneAsync(page);
        return page;
    }

    public async Task<Page?> UpdateAsync(Page page)
    {
        var expected = page.Revision;
        page.Revision = await ReserveRevisionsAsync(1);
        page.UpdatedAt = DateTime.UtcNow;
        page.Domain = Zone(page.Domain);
        var result = await _pages.ReplaceOneAsync(RevisionFilter(page.Id, expected), page);
        return result.MatchedCount == 1 ? page : null;
    }

    public async Task<bool> DeleteAsync(string id, long expectedRevision)
    {
        var result = await _pages.DeleteOneAsync(RevisionFilter(id, expectedRevision));
        return result.DeletedCount > 0;
    }

    private static FilterDefinition<Page> RevisionFilter(string id, long revision) =>
        Builders<Page>.Filter.Eq(p => p.Id, id) & Builders<Page>.Filter.Eq(p => p.Revision, revision);

    // The counter survives content restores, which can reinsert a page with the same ID.
    private async Task<long> ReserveRevisionsAsync(int count)
    {
        var counter = await _counters.FindOneAndUpdateAsync(
            Builders<BsonDocument>.Filter.Eq("_id", "page-revisions"),
            Builders<BsonDocument>.Update.Inc("value", (long)count),
            new FindOneAndUpdateOptions<BsonDocument> { IsUpsert = true, ReturnDocument = ReturnDocument.After });
        return counter["value"].ToInt64() - count + 2;
    }

    public async Task<bool> SlugExistsAsync(string slug, string? domain) =>
        await _pages.CountDocumentsAsync(p => p.Slug == slug && p.Domain == Zone(domain)) > 0;

    public async Task DeleteAllAsync() =>
        await _pages.DeleteManyAsync(FilterDefinition<Page>.Empty);

    public async Task InsertManyAsync(IReadOnlyCollection<Page> pages)
    {
        if (pages.Count == 0)
            return;

        var revision = await ReserveRevisionsAsync(pages.Count);
        foreach (var page in pages)
        {
            page.Domain = Zone(page.Domain);
            page.Revision = revision++;
        }
        await _pages.InsertManyAsync(pages);
    }

    /// Каноническая зона: null/пусто/пробелы = default-зона. Пустая строка никогда
    /// не персистится и не используется в фильтрах — иначе документы default-зоны
    /// (без поля domain) были бы невидимы для запроса по "".
    private static string? Zone(string? domain) =>
        string.IsNullOrWhiteSpace(domain) ? null : domain;
}
