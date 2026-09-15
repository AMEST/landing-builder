using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;
using MongoDB.Driver;

namespace LandingBuilder.Data.Repositories;

public class FormRepository : IFormRepository
{
    private readonly IMongoCollection<Form> _forms;

    public FormRepository(IMongoDatabase database)
    {
        _forms = database.GetCollection<Form>("forms");
    }

    public async Task<Form?> GetByIdAsync(string id) =>
        await _forms.Find(f => f.Id == id).FirstOrDefaultAsync();

    public async Task<List<Form>> GetAllAsync() =>
        await _forms.Find(_ => true)
            .SortByDescending(f => f.CreatedAt)
            .ToListAsync();

    public async Task<Form> CreateAsync(Form form)
    {
        await _forms.InsertOneAsync(form);
        return form;
    }

    public async Task<Form> UpdateAsync(Form form)
    {
        await _forms.ReplaceOneAsync(f => f.Id == form.Id, form);
        return form;
    }

    public async Task<bool> DeleteAsync(string id)
    {
        var result = await _forms.DeleteOneAsync(f => f.Id == id);
        return result.DeletedCount > 0;
    }

    public async Task DeleteAllAsync() =>
        await _forms.DeleteManyAsync(FilterDefinition<Form>.Empty);

    public async Task InsertManyAsync(IReadOnlyCollection<Form> forms)
    {
        if (forms.Count > 0)
            await _forms.InsertManyAsync(forms);
    }
}
