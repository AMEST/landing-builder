using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;
using MongoDB.Driver;

namespace LandingBuilder.Data.Repositories;

public class VirtualHostRepository : IVirtualHostRepository
{
    private readonly IMongoDatabase _database;
    private readonly IMongoCollection<VirtualHost> _hosts;

    public VirtualHostRepository(IMongoDatabase database)
    {
        _database = database;
        _hosts = database.GetCollection<VirtualHost>("virtual_hosts");

        var domainIndex = new CreateIndexModel<VirtualHost>(
            Builders<VirtualHost>.IndexKeys.Ascending(h => h.Domain),
            new CreateIndexOptions { Unique = true });
        _hosts.Indexes.CreateMany(new[] { domainIndex });
    }

    public async Task<VirtualHost?> GetByDomainAsync(string domain) =>
        await _hosts.Find(h => h.Domain == domain).FirstOrDefaultAsync();

    public async Task<VirtualHost?> GetByIdAsync(string id) =>
        await _hosts.Find(h => h.Id == id).FirstOrDefaultAsync();

    public async Task<List<VirtualHost>> GetAllAsync() =>
        await _hosts.Find(_ => true)
            .SortBy(h => h.Domain)
            .ToListAsync();

    public async Task<VirtualHost> CreateAsync(VirtualHost host)
    {
        await _hosts.InsertOneAsync(host);
        return host;
    }

    public async Task<bool> DeleteAsync(string id)
    {
        var result = await _hosts.DeleteOneAsync(h => h.Id == id);
        return result.DeletedCount > 0;
    }

    public async Task<bool> DomainExistsAsync(string domain) =>
        await _hosts.CountDocumentsAsync(h => h.Domain == domain) > 0;

    public async Task<int> CountBoundPagesAsync(string domain)
    {
        var pages = _database.GetCollection<Page>("pages");
        return (int)await pages.CountDocumentsAsync(p => p.Domain == domain);
    }

    public async Task DeleteAllAsync() =>
        await _hosts.DeleteManyAsync(FilterDefinition<VirtualHost>.Empty);

    public async Task InsertManyAsync(IReadOnlyCollection<VirtualHost> hosts)
    {
        if (hosts.Count > 0)
            await _hosts.InsertManyAsync(hosts);
    }
}