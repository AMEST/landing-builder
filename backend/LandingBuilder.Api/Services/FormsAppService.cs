using LandingBuilder.Api.Authorization;
using System.Globalization;
using System.Net;
using System.Text;
using LandingBuilder.Core.Interfaces;
using LandingBuilder.Api.Mappers;
using LandingBuilder.Core.Services;
using LandingBuilder.Core.Models;
using LandingBuilder.Shared.DTOs;
using MongoDB.Bson;

namespace LandingBuilder.Api.Services;

public class FormsAppService : IFormsAppService
{
    private readonly IUserAccessAppService _access;
    private readonly IFormRepository _forms;
    private readonly ISubmissionRepository _submissions;
    private readonly RateLimiter _rateLimiter;
    private readonly TelegramNotifier _telegram;
    private readonly IPreferredLanguageService _language;

    public FormsAppService(
        IFormRepository forms,
        ISubmissionRepository submissions,
        RateLimiter rateLimiter,
        TelegramNotifier telegram,
        IPreferredLanguageService language, IUserAccessAppService access)
    {
        _access = access;
        _forms = forms;
        _submissions = submissions;
        _rateLimiter = rateLimiter;
        _telegram = telegram;
        _language = language;
    }

    public async Task<List<FormDto>> ListAsync(string userId)
    {
        await _access.EnsureAsync(userId, UserPermissions.Forms);
        var forms = await _forms.GetAllAsync();
        return forms.Select(f => f.ToDto()).ToList();
    }

    public async Task<FormFullDto?> GetAsync(string userId, string id)
    {
        await _access.EnsureAsync(userId, UserPermissions.Forms);
        var form = await _forms.GetByIdAsync(id);
        return form?.ToFullDto();
    }

    public async Task<FormFullDto> CreateAsync(string userId, FormFullDto request)
    {
        await _access.EnsureAsync(userId, UserPermissions.Forms);
        var (valid, error) = ValidateForm(request);
        if (!valid)
            throw new DomainValidationException("invalid_form", error);

        var form = request.ToForm();
        form.Id = string.Empty;
        form.CreatedAt = DateTime.UtcNow;
        await _forms.CreateAsync(form);
        return form.ToFullDto();
    }

    public async Task<FormFullDto?> UpdateAsync(string userId, string id, FormFullDto request)
    {
        await _access.EnsureAsync(userId, UserPermissions.Forms);
        var form = await _forms.GetByIdAsync(id);
        if (form is null) return null;

        var (valid, error) = ValidateForm(request);
        if (!valid)
            throw new DomainValidationException("invalid_form", error);

        var incoming = request.ToForm();
        form.Name = incoming.Name;
        form.Fields = incoming.Fields;
        form.SubmitLabel = incoming.SubmitLabel;
        form.SuccessMessage = incoming.SuccessMessage;
        form.Notifications = incoming.Notifications;
        form.AntiSpam = incoming.AntiSpam;

        await _forms.UpdateAsync(form);
        return form.ToFullDto();
    }

    public async Task<bool> DeleteAsync(string userId, string id)
    {
        await _access.EnsureAsync(userId, UserPermissions.Forms);
        return await _forms.DeleteAsync(id);
    }

    public async Task<PagedSubmissionsDto?> FormSubmissionsAsync(
        string userId, string id, int page, int pageSize, string? status)
    {
        await _access.EnsureAsync(userId, UserPermissions.Submissions);
        var form = await _forms.GetByIdAsync(id);
        if (form is null) return null;

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var all = await _submissions.GetByFormIdAsync(id, page, pageSize, status);
        var total = await _submissions.CountByFormIdAsync(id, status);

        return new PagedSubmissionsDto(
            all.Select(s => s.ToSummary()).ToList(), total, page, pageSize);
    }

    public async Task<CsvFileResult?> ExportFormCsvAsync(string userId, string id, string? status)
    {
        await _access.EnsureAsync(userId, UserPermissions.Submissions);
        var form = await _forms.GetByIdAsync(id);
        if (form is null) return null;

        var items = await _submissions.GetByFormIdAsync(id, 1, 10000, status);
        var csv = BuildCsv(form, items);
        return new CsvFileResult(
            Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(),
            $"{form.Name}-заявки-{DateTime.UtcNow:yyyyMMdd}.csv");
    }

    public async Task<PublicFormDto?> GetPublicAsync(string formId)
    {
        var form = await _forms.GetByIdAsync(formId);
        return form?.ToPublicDto(formId);
    }

    public async Task<SubmitResultDto> SubmitAsync(
        string formId, Dictionary<string, object> body, string ip, string? userAgent, string? referer)
    {
        var form = await _forms.GetByIdAsync(formId);
        if (form is null)
            throw new DomainValidationException("form_not_found", _language.Text("Форма не найдена", "Form not found"), 404);

        if (!await _rateLimiter.AllowAsync($"submit:{ip}", 3, TimeSpan.FromMinutes(10)))
            throw new DomainValidationException("rate_limited", _language.Text("Слишком много отправок", "Too many submissions"), 429);

        var honeypot = form.AntiSpam?.HoneypotField;

        // Honeypot: имитируем успех, но заявку не сохраняем.
        if (!string.IsNullOrEmpty(honeypot) &&
            body.TryGetValue(honeypot, out var hpValue) &&
            hpValue?.ToString() is { Length: > 0 })
        {
            return new SubmitResultDto(true, form.SuccessMessage);
        }

        var minTimeMs = form.AntiSpam?.MinSubmitTimeMs ?? 2000;
        if (body.TryGetValue("_pageOpenedAt", out var openedAt))
        {
            if (long.TryParse(openedAt?.ToString(), out var openedMs))
            {
                var elapsedMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - openedMs;
                if (elapsedMs < minTimeMs)
                    return new SubmitResultDto(true, form.SuccessMessage);
            }
        }

        var validationError = Validate(form, body);
        if (validationError is not null)
            throw new DomainValidationException("validation_error", validationError);

        var data = Sanitize(form, body);

        var rawPageId = body.TryGetValue("_pageId", out var pageIdValue)
            ? pageIdValue?.ToString() ?? ""
            : "";

        await _submissions.CreateAsync(new Submission
        {
            FormId = formId,
            PageId = ObjectId.TryParse(rawPageId, out _) ? rawPageId : null,
            Data = data,
            Status = "new",
            Meta = new SubmissionMeta
            {
                Ip = ip,
                UserAgent = userAgent ?? string.Empty,
                Referer = referer ?? string.Empty,
                CreatedAt = DateTime.UtcNow
            }
        });

        var tg = form.Notifications?.Telegram;
        if (tg is { Enabled: true } && !string.IsNullOrEmpty(tg.ChatId))
        {
            _ = Task.Run(() => _telegram.SendAsync(
                tg.ChatId,
                string.IsNullOrEmpty(tg.Template) ? BuildDefaultTemplate(form) : tg.Template!,
                data));
        }

        return new SubmitResultDto(true, form.SuccessMessage);
    }

    private string? Validate(Form form, Dictionary<string, object> body)
    {
        foreach (var field in form.Fields.Where(f => f.Type != "checkbox"))
        {
            var exists = body.TryGetValue(field.Key, out var raw);
            var value = raw?.ToString() ?? "";

            if (field.Required && (!exists || string.IsNullOrWhiteSpace(value)))
                return _language.Text($"Поле «{field.Label}» обязательно", $"Field '{field.Label}' is required");

            if (field.Validation?.MaxLength is int max && value.Length > max)
                return _language.Text($"Поле «{field.Label}» слишком длинное (макс. {max})", $"Field '{field.Label}' is too long (maximum {max})");

            if (!exists || string.IsNullOrWhiteSpace(value)) continue;

            if (field.Type == "email" && !IsValidEmail(value))
                return _language.Text($"Некорректный email в поле «{field.Label}»", $"Field '{field.Label}' must contain a valid email address");

            if (field.Type == "number" && !double.TryParse(value, out _))
                return _language.Text($"Поле «{field.Label}» должно быть числом", $"Field '{field.Label}' must be a number");
        }

        foreach (var field in form.Fields.Where(f => f.Type == "checkbox"))
        {
            var exists = body.TryGetValue(field.Key, out var raw);
            var checkedValue = raw?.ToString();
            if (field.Required && (!exists || checkedValue is not ("true" or "True" or "on")))
                return _language.Text($"Необходимо согласие: «{field.Label}»", $"Consent is required: '{field.Label}'");
        }

        return null;
    }

    private static Dictionary<string, object> Sanitize(Form form, Dictionary<string, object> body)
    {
        var result = new Dictionary<string, object>();
        var selectOptions = form.Fields
            .Where(f => f.Type == "select")
            .ToDictionary(f => f.Key, f => new HashSet<string>(f.Options ?? new List<string>()));

        foreach (var field in form.Fields)
        {
            if (!body.TryGetValue(field.Key, out var raw)) continue;
            var value = raw?.ToString() ?? "";

            switch (field.Type)
            {
                case "number":
                    if (double.TryParse(value, out var num))
                        result[field.Key] = num;
                    break;
                case "checkbox":
                    result[field.Key] = value is "true" or "True" or "on";
                    break;
                case "select":
                    if (selectOptions[field.Key].Contains(value))
                        result[field.Key] = value;
                    break;
                default:
                    result[field.Key] = WebUtility.HtmlEncode(value.Trim());
                    break;
            }
        }

        return result;
    }

    private static bool IsValidEmail(string email) =>
        email.Contains('@') && email.IndexOf('.', email.IndexOf('@')) > email.IndexOf('@') + 1;

    private static string BuildDefaultTemplate(Form form)
    {
        var sb = new StringBuilder("Новая заявка:");
        foreach (var field in form.Fields.Where(f => f.Type != "checkbox"))
            sb.Append($"\n{field.Label}: {{{{{field.Key}}}}}");
        return sb.ToString();
    }

    private static string BuildCsv(Form form, IReadOnlyList<Submission> items)
    {
        var sb = new StringBuilder();
        sb.Append("id;status;createdAt;").AppendJoin(';', form.Fields.Select(f => CsvFormat.Escape(f.Label))).AppendLine();

        foreach (var item in items)
        {
            sb.Append(item.Id).Append(';')
              .Append(item.Status).Append(';')
              .Append(item.Meta.CreatedAt.ToString("O", CultureInfo.InvariantCulture)).Append(';')
              .AppendJoin(';', form.Fields.Select(f => CsvFormat.Escape(item.Data.GetValueOrDefault(f.Key)?.ToString() ?? "")))
              .AppendLine();
        }
        return sb.ToString();
    }

    private static readonly HashSet<string> AllowedFieldTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "text", "email", "phone", "textarea", "select", "checkbox", "number", "date"
    };

    private (bool Valid, string Error) ValidateForm(FormFullDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            return (false, _language.Text("Название формы обязательно", "Form name is required"));

        if (dto.Fields.Count == 0)
            return (false, _language.Text("Добавьте хотя бы одно поле", "Add at least one field"));

        var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var field in dto.Fields)
        {
            if (string.IsNullOrWhiteSpace(field.Key) || string.IsNullOrWhiteSpace(field.Label))
                return (false, _language.Text("У каждого поля должны быть key и label", "Every field must have a key and label"));
            if (!keys.Add(field.Key))
                return (false, _language.Text($"Ключ поля '{field.Key}' дублируется", $"Field key '{field.Key}' is duplicated"));
            if (!AllowedFieldTypes.Contains(field.Type))
                return (false, _language.Text($"Тип поля '{field.Type}' не поддерживается", $"Field type '{field.Type}' is not supported"));
            if (field.Type == "select")
            {
                if (field.Options is null || field.Options.Count < 2)
                    return (false, _language.Text($"У select-поля '{field.Key}' должно быть минимум 2 варианта", $"Select field '{field.Key}' must have at least two options"));
                if (field.Options.Any(o => string.IsNullOrWhiteSpace(o)))
                    return (false, _language.Text($"У select-поля '{field.Key}' есть пустой вариант", $"Select field '{field.Key}' has an empty option"));
            }
        }
        return (true, string.Empty);
    }
}
