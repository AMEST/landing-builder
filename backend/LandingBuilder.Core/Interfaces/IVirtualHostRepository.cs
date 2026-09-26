using LandingBuilder.Core.Models;

namespace LandingBuilder.Core.Interfaces;

public interface IVirtualHostRepository
{
    Task<VirtualHost?> GetByDomainAsync(string domain);
    Task<VirtualHost?> GetByIdAsync(string id);
    Task<List<VirtualHost>> GetAllAsync();
    Task<VirtualHost> CreateAsync(VirtualHost host);
    Task<bool> DeleteAsync(string id);
    Task<bool> DomainExistsAsync(string domain);
    Task<int> CountBoundPagesAsync(string domain);
    Task DeleteAllAsync();
    Task InsertManyAsync(IReadOnlyCollection<VirtualHost> hosts);
}