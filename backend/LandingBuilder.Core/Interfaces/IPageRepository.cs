using LandingBuilder.Core.Models;

namespace LandingBuilder.Core.Interfaces;

public interface IPageRepository
{
    Task InitializeAsync();
    Task<Page?> GetBySlugAsync(string slug, string? domain);
    Task<Page?> GetByIdAsync(string id);
    Task<Page?> GetHomeAsync(string? domain);
    Task<List<Page>> GetAllAsync();
    Task<(List<Page> Items, long Total)> ListAsync(bool filterDomain, string? domain, string? status, string? search, int page, int pageSize);
    Task<List<Page>> GetByDomainAsync(string? domain);
    Task<Page> CreateAsync(Page page);
    Task<Page?> UpdateAsync(Page page);
    Task<bool> DeleteAsync(string id, long expectedRevision);
    Task<bool> SlugExistsAsync(string slug, string? domain);
    Task<Page?> SetHomeAsync(Page page, bool isHome);
    Task DeleteAllAsync();
    Task InsertManyAsync(IReadOnlyCollection<Page> pages);
}
