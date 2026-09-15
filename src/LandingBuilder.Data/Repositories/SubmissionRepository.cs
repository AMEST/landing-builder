using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;
using MongoDB.Driver;

namespace LandingBuilder.Data.Repositories;

public class SubmissionRepository : ISubmissionRepository
{
    private readonly IMongoCollection<Submission> _submissions;

    public SubmissionRepository(IMongoDatabase database)
    {
        _submissions = database.GetCollection<Submission>("submissions");
        
        var formIndex = new CreateIndexModel<Submission>(
            Builders<Submission>.IndexKeys
                .Ascending(s => s.FormId)
                .Descending(s => s.Meta.CreatedAt));
        var statusIndex = new CreateIndexModel<Submission>(
            Builders<Submission>.IndexKeys.Ascending(s => s.Status));
        _submissions.Indexes.CreateMany(new[] { formIndex, statusIndex });
    }

    public async Task<Submission?> GetByIdAsync(string id) =>
        await _submissions.Find(s => s.Id == id).FirstOrDefaultAsync();

    public async Task<List<Submission>> GetByFormIdAsync(string formId, int page, int pageSize, string? status = null)
    {
        var filter = Builders<Submission>.Filter.Eq(s => s.FormId, formId);
        if (!string.IsNullOrEmpty(status))
            filter = Builders<Submission>.Filter.And(filter, Builders<Submission>.Filter.Eq(s => s.Status, status));

        return await _submissions.Find(filter)
            .SortByDescending(s => s.Meta.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Limit(pageSize)
            .ToListAsync();
    }

    public async Task<List<Submission>> GetAllAsync(string? formId = null, string? status = null, DateTime? from = null, DateTime? to = null)
    {
        var filter = BuildFilter(formId, status, from, to);
        return await _submissions.Find(filter)
            .SortByDescending(s => s.Meta.CreatedAt)
            .ToListAsync();
    }

    public async Task<List<Submission>> GetPagedAsync(string? formId, string? status, DateTime? from, DateTime? to, int page, int pageSize)
    {
        var filter = BuildFilter(formId, status, from, to);
        return await _submissions.Find(filter)
            .SortByDescending(s => s.Meta.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Limit(pageSize)
            .ToListAsync();
    }

    public async Task<long> CountAsync(string? formId = null, string? status = null, DateTime? from = null, DateTime? to = null)
    {
        var filter = BuildFilter(formId, status, from, to);
        return await _submissions.CountDocumentsAsync(filter);
    }

    private static FilterDefinition<Submission> BuildFilter(string? formId, string? status, DateTime? from, DateTime? to)
    {
        var filters = new List<FilterDefinition<Submission>>();

        if (!string.IsNullOrEmpty(formId))
            filters.Add(Builders<Submission>.Filter.Eq(s => s.FormId, formId));
        if (!string.IsNullOrEmpty(status))
            filters.Add(Builders<Submission>.Filter.Eq(s => s.Status, status));
        if (from.HasValue)
            filters.Add(Builders<Submission>.Filter.Gte(s => s.Meta.CreatedAt, from.Value));
        if (to.HasValue)
            filters.Add(Builders<Submission>.Filter.Lte(s => s.Meta.CreatedAt, to.Value));

        return filters.Any()
            ? Builders<Submission>.Filter.And(filters)
            : Builders<Submission>.Filter.Empty;
    }

    public async Task<Submission> CreateAsync(Submission submission)
    {
        await _submissions.InsertOneAsync(submission);
        return submission;
    }

    public async Task<Submission> UpdateAsync(Submission submission)
    {
        await _submissions.ReplaceOneAsync(s => s.Id == submission.Id, submission);
        return submission;
    }

    public async Task<bool> DeleteAsync(string id)
    {
        var result = await _submissions.DeleteOneAsync(s => s.Id == id);
        return result.DeletedCount > 0;
    }

    public async Task<long> CountByFormIdAsync(string formId, string? status = null)
    {
        var filter = Builders<Submission>.Filter.Eq(s => s.FormId, formId);
        if (!string.IsNullOrEmpty(status))
            filter = Builders<Submission>.Filter.And(filter, Builders<Submission>.Filter.Eq(s => s.Status, status));
        return await _submissions.CountDocumentsAsync(filter);
    }

    public async Task DeleteAllAsync() =>
        await _submissions.DeleteManyAsync(FilterDefinition<Submission>.Empty);

    public async Task InsertManyAsync(IReadOnlyCollection<Submission> submissions)
    {
        if (submissions.Count > 0)
            await _submissions.InsertManyAsync(submissions);
    }
}
