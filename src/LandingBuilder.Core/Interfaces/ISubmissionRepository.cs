using LandingBuilder.Core.Models;

namespace LandingBuilder.Core.Interfaces;

public interface ISubmissionRepository
{
    Task<Submission?> GetByIdAsync(string id);
    Task<List<Submission>> GetByFormIdAsync(string formId, int page, int pageSize, string? status = null);
    Task<List<Submission>> GetAllAsync(string? formId = null, string? status = null, DateTime? from = null, DateTime? to = null);
    Task<List<Submission>> GetPagedAsync(string? formId, string? status, DateTime? from, DateTime? to, int page, int pageSize);
    Task<Submission> CreateAsync(Submission submission);
    Task<Submission> UpdateAsync(Submission submission);
    Task<bool> DeleteAsync(string id);
    Task<long> CountByFormIdAsync(string formId, string? status = null);
    Task<long> CountAsync(string? formId = null, string? status = null, DateTime? from = null, DateTime? to = null);
    Task DeleteAllAsync();
    Task InsertManyAsync(IReadOnlyCollection<Submission> submissions);
}
