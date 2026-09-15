using LandingBuilder.Core.Models;

namespace LandingBuilder.Core.Interfaces;

public interface IPageRepository
{
    Task<Page?> GetBySlugAsync(string slug);
    Task<Page?> GetByIdAsync(string id);
    Task<Page?> GetHomeAsync();
    Task<List<Page>> GetAllAsync();
    Task<Page> CreateAsync(Page page);
    Task<Page> UpdateAsync(Page page);
    Task<bool> DeleteAsync(string id);
    Task<bool> SlugExistsAsync(string slug);
    Task<Page> SetHomeAsync(string id);
    Task DeleteAllAsync();
    Task InsertManyAsync(IReadOnlyCollection<Page> pages);
}
