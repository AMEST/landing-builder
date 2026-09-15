using LandingBuilder.Core.Models;

namespace LandingBuilder.Core.Interfaces;

public interface IFormRepository
{
    Task<Form?> GetByIdAsync(string id);
    Task<List<Form>> GetAllAsync();
    Task<Form> CreateAsync(Form form);
    Task<Form> UpdateAsync(Form form);
    Task<bool> DeleteAsync(string id);
    Task DeleteAllAsync();
    Task InsertManyAsync(IReadOnlyCollection<Form> forms);
}
