using LandingBuilder.Api.Authorization;
using System.Globalization;
using System.Text;
using LandingBuilder.Core.Interfaces;
using LandingBuilder.Api.Mappers;
using LandingBuilder.Core.Services;
using LandingBuilder.Core.Models;
using LandingBuilder.Shared.DTOs;

namespace LandingBuilder.Api.Services;

public class SubmissionsAppService : ISubmissionsAppService
{
    private readonly IUserAccessAppService _access;
    private readonly ISubmissionRepository _submissions;
    private readonly IFormRepository _forms;
    private readonly IPreferredLanguageService _language;

    public SubmissionsAppService(
        ISubmissionRepository submissions, IFormRepository forms, IPreferredLanguageService language, IUserAccessAppService access)
    {
        _access = access;
        _submissions = submissions;
        _forms = forms;
        _language = language;
    }

    public async Task<List<SubmissionFormOptionDto>> FormOptionsAsync(string userId)
    {
        await _access.EnsureAsync(userId, UserPermissions.FormOptions);
        var forms = await _forms.GetAllAsync();
        return forms.Select(f => f.ToSubmissionOption()).ToList();
    }

    public async Task<PagedSubmissionsDto> ListAsync(
        string userId, string? formId, string? status, DateTime? from, DateTime? to, int page, int pageSize)
    {
        await _access.EnsureAsync(userId, UserPermissions.Submissions);
        page = Math.Clamp(page, 1, 1_000_000);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var items = await _submissions.GetPagedAsync(formId, status, from, to, page, pageSize);
        var total = await _submissions.CountAsync(formId, status, from, to);

        return new PagedSubmissionsDto(
            items.Select(s => s.ToSummary()).ToList(), total, page, pageSize);
    }

    public async Task<SubmissionSummaryDto?> GetAsync(string userId, string id)
    {
        await _access.EnsureAsync(userId, UserPermissions.Submissions);
        return (await _submissions.GetByIdAsync(id))?.ToSummary();
    }

    public async Task<CsvFileResult> ExportCsvAsync(string userId, string? formId, string? status, DateTime? from = null, DateTime? to = null)
    {
        await _access.EnsureAsync(userId, UserPermissions.Submissions);
        var items = await _submissions.GetAllAsync(formId, status, from, to);

        var fields = new List<FormField>();
        if (!string.IsNullOrWhiteSpace(formId))
        {
            var form = await _forms.GetByIdAsync(formId);
            if (form is not null) fields = form.Fields;
        }

        var csv = BuildCsv(fields, items);
        var fileName = $"заявки-{DateTime.UtcNow:yyyyMMdd-HHmm}.csv";
        return new CsvFileResult(
            Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(), fileName);
    }

    public async Task<SubmissionSummaryDto?> PatchAsync(string userId, string id, SubmissionPatchRequest request)
    {
        await _access.EnsureAsync(userId, UserPermissions.Submissions);
        var submission = await _submissions.GetByIdAsync(id);
        if (submission is null) return null;

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            if (request.Status is not ("new" or "processed" or "spam"))
                throw new DomainValidationException("invalid_status",
                    _language.Text("Допустимые статусы: new, processed, spam", "Allowed statuses: new, processed, spam"));
            submission.Status = request.Status;
        }
        submission.Notes = request.Notes ?? submission.Notes;

        await _submissions.UpdateAsync(submission);
        return submission.ToSummary();
    }

    public async Task<bool> DeleteAsync(string userId, string id)
    {
        await _access.EnsureAsync(userId, UserPermissions.Submissions);
        return await _submissions.DeleteAsync(id);
    }

    private static string BuildCsv(List<FormField> fields, List<Submission> items)
    {
        // Если полей формы нет (глобальный экспорт) — строим колонки из данных заявок.
        var columns = fields.Count > 0
            ? fields.Select(f => f.Key).ToList()
            : items.SelectMany(i => i.Data.Keys).Distinct().ToList();

        var sb = new StringBuilder();
        sb.Append("id;status;createdAt;").AppendJoin(';', fields.Count > 0
            ? fields.Select(f => CsvFormat.Escape(f.Label))
            : columns.Select(c => CsvFormat.Escape(c))).AppendLine();

        foreach (var item in items)
        {
            sb.Append(item.Id).Append(';')
              .Append(item.Status).Append(';')
              .Append(item.Meta.CreatedAt.ToString("O", CultureInfo.InvariantCulture)).Append(';')
              .AppendJoin(';', columns.Select(c => CsvFormat.Escape(item.Data.GetValueOrDefault(c)?.ToString() ?? "")))
              .AppendLine();
        }
        return sb.ToString();
    }
}
