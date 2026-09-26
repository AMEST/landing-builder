using LandingBuilder.Core.Models;

namespace LandingBuilder.Core.Interfaces;

public interface IPageRepository
{
    Task<Page?> GetBySlugAsync(string slug, string? domain);
    Task<Page?> GetByIdAsync(string id);
    Task<Page?> GetHomeAsync(string? domain);
    Task<List<Page>> GetAllAsync();
    Task<List<Page>> GetByDomainAsync(string? domain);
    Task<Page> CreateAsync(Page page);
    Task<Page> UpdateAsync(Page page);
    Task<bool> DeleteAsync(string id);
    Task<bool> SlugExistsAsync(string slug, string? domain);
    Task<Page> SetHomeAsync(string id, string? domain);
    Task DeleteAllAsync();
    Task InsertManyAsync(IReadOnlyCollection<Page> pages);
}