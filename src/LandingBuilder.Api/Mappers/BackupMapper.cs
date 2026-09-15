using System.Text.Json;
using LandingBuilder.Core.Models;
using LandingBuilder.Shared.DTOs;

namespace LandingBuilder.Api.Mappers;

public static class BackupMapper
{
    public static BackupSubmissionDto ToBackupDto(this Submission s) => new(
        s.Id,
        s.FormId,
        s.PageId,
        s.Data,
        s.Status,
        s.Notes,
        s.Meta.Ip,
        s.Meta.UserAgent,
        s.Meta.Referer,
        s.Meta.CreatedAt);

    public static Submission ToSubmission(this BackupSubmissionDto d) => new()
    {
        Id = d.Id,
        FormId = d.FormId,
        PageId = d.PageId,
        Data = NormalizeData(d.Data),
        Status = d.Status,
        Notes = d.Notes,
        Meta = new SubmissionMeta
        {
            Ip = d.Ip,
            UserAgent = d.UserAgent,
            Referer = d.Referer,
            CreatedAt = d.CreatedAt
        }
    };

    // После JSON-десериализации значения Data приходят как JsonElement, а ObjectSerializer
    // ссылaется сам с такими значениями (в отличие от BlockNode.Props, у которого есть кастомный
    // сериалайзер). Приводим к нативным типам — как их сохраняет и обычный флоу (string/double/bool).
    private static Dictionary<string, object> NormalizeData(Dictionary<string, object>? data)
    {
        if (data is null || data.Count == 0) return new();

        var result = new Dictionary<string, object>(data.Count);
        foreach (var kv in data)
            result[kv.Key] = kv.Value is JsonElement je ? ToNative(je) : kv.Value;
        return result;
    }

    private static object ToNative(JsonElement el) => el.ValueKind switch
    {
        JsonValueKind.String => el.GetString() ?? string.Empty,
        JsonValueKind.Number => el.TryGetInt64(out var l) ? l : el.GetDouble(),
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        JsonValueKind.Null => null!,
        JsonValueKind.Object => el.EnumerateObject().ToDictionary(p => p.Name, p => ToNative(p.Value)),
        JsonValueKind.Array => el.EnumerateArray().Select(ToNative).ToList(),
        _ => el.GetRawText()
    };
}