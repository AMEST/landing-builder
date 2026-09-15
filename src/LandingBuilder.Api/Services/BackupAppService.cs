using System.IO.Compression;
using System.Text.Json;
using LandingBuilder.Api.Mappers;
using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;
using LandingBuilder.Core.Services;
using LandingBuilder.Core.Settings;
using LandingBuilder.Shared.DTOs;
using Microsoft.Extensions.Options;

namespace LandingBuilder.Api.Services;

public class BackupAppService : IBackupAppService
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private const string BackupSchemaVersion = "1";
    private const int GridFsChunkSize = 261120;

    private readonly IPageRepository _pages;
    private readonly IFormRepository _forms;
    private readonly ISubmissionRepository _submissions;
    private readonly ISiteSettingsRepository _settings;
    private readonly IMediaRepository _media;
    private readonly IOptions<BackupOptions> _opts;

    public BackupAppService(
        IPageRepository pages,
        IFormRepository forms,
        ISubmissionRepository submissions,
        ISiteSettingsRepository settings,
        IMediaRepository media,
        IOptions<BackupOptions> opts)
    {
        _pages = pages;
        _forms = forms;
        _submissions = submissions;
        _settings = settings;
        _media = media;
        _opts = opts;
    }

    public async Task<BackupFileResult> ExportContentAsync(string userId)
    {
        var settings = await _settings.GetAsync();
        var pages = await _pages.GetAllAsync();
        var forms = await _forms.GetAllAsync();
        var subs = await _submissions.GetAllAsync();

        var content = new BackupContentDto(
            BackupSchemaVersion,
            DateTime.UtcNow,
            settings?.ToDto(),
            pages.Select(p => p.ToDto()).ToList(),
            forms.Select(f => f.ToFullDto()).ToList(),
            subs.Select(s => s.ToBackupDto()).ToList());

        var json = JsonSerializer.SerializeToUtf8Bytes(content, JsonOpts);
        var fileName = $"landing-backup-content-{DateTime.UtcNow:yyyyMMdd-HHmmss}.json";
        return new BackupFileResult(json, "application/json; charset=utf-8", fileName);
    }

    public async Task<BackupSummaryDto> ImportContentAsync(string userId, byte[] content)
    {
        var maxBytes = _opts.Value.MaxContentMb * 1024L * 1024L;
        if (content.Length > maxBytes)
            throw new DomainValidationException("backup_too_large",
                $"Размер бэкапа превышает лимит {_opts.Value.MaxContentMb} МБ", 400);

        BackupContentDto dto;
        try { dto = JsonSerializer.Deserialize<BackupContentDto>(content, JsonOpts)!; }
        catch { throw new DomainValidationException("invalid_backup", "Файл не является валидным бэкапом", 400); }

        if (dto is null)
            throw new DomainValidationException("invalid_backup", "Файл бэкапа пуст", 400);
        if (dto.SchemaVersion != BackupSchemaVersion)
            throw new DomainValidationException("unsupported_backup_version",
                $"Версия формата '{dto.SchemaVersion}' не поддерживается (ожидается '{BackupSchemaVersion}')", 400);

        var pageList = dto.Pages ?? new();
        var formList = dto.Forms ?? new();
        var subList = dto.Submissions ?? new();

        ValidatePages(pageList);
        ValidateForms(formList);

        var pageEntities = pageList.Select(p => p.ToEntity()).ToList();
        var formEntities = formList.Select(f => f.ToForm()).ToList();
        var subEntities = subList.Select(s => s.ToSubmission()).ToList();

        await _pages.DeleteAllAsync();
        await _pages.InsertManyAsync(pageEntities);

        await _forms.DeleteAllAsync();
        await _forms.InsertManyAsync(formEntities);

        await _submissions.DeleteAllAsync();
        await _submissions.InsertManyAsync(subEntities);

        if (dto.Settings is { } settingsDto)
            await _settings.UpsertAsync(settingsDto.ToEntity());

        return new BackupSummaryDto(pageEntities.Count, formEntities.Count, subEntities.Count, 0);
    }

    public async Task<BackupFileResult> ExportMediaAsync(string userId)
    {
        var items = await _media.GetAllAsync();
        var manifestEntries = new List<MediaManifestEntryDto>(items.Count);
        var memory = new MemoryStream();

        using (var zip = new ZipArchive(memory, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var meta in items)
            {
                var bytes = await _media.ReadAllBytesAsync(meta.Id);
                if (bytes is null || bytes.Length == 0) continue;

                var entryName = $"media/{meta.Id}";
                var entry = zip.CreateEntry(entryName);
                await using var stream = entry.Open();
                await stream.WriteAsync(bytes);

                manifestEntries.Add(new MediaManifestEntryDto(
                    meta.Id, meta.FileName, meta.OriginalName, meta.ContentType,
                    meta.UploadedBy, meta.UploadDate, meta.Size));
            }

            var manifest = new MediaManifestDto(BackupSchemaVersion, manifestEntries);
            var manifestEntry = zip.CreateEntry("manifest.json");
            await using (var manifestStream = manifestEntry.Open())
            {
                var manifestJson = JsonSerializer.SerializeToUtf8Bytes(manifest, JsonOpts);
                await manifestStream.WriteAsync(manifestJson);
            }
        }

        var fileName = $"landing-backup-media-{DateTime.UtcNow:yyyyMMdd-HHmmss}.zip";
        return new BackupFileResult(memory.ToArray(), "application/zip", fileName);
    }

    public async Task<BackupSummaryDto> ImportMediaAsync(string userId, byte[] zipContent)
    {
        var maxBytes = _opts.Value.MaxMediaMb * 1024L * 1024L;
        if (zipContent.Length > maxBytes)
            throw new DomainValidationException("backup_too_large",
                $"Размер бэкапа превышает лимит {_opts.Value.MaxMediaMb} МБ", 400);

        MediaManifestDto manifest;
        List<MediaRestoreItem> items;

        try
        {
            using var archiveStream = new MemoryStream(zipContent, writable: false);
            using var zip = new ZipArchive(archiveStream, ZipArchiveMode.Read);
            var manifestEntry = zip.GetEntry("manifest.json");
            if (manifestEntry is null)
                throw new DomainValidationException("invalid_backup", "manifest.json не найден в архиве", 400);

            using (var manifestStream = manifestEntry.Open())
            using (var manifestMs = new MemoryStream())
            {
                await manifestStream.CopyToAsync(manifestMs);
                manifest = JsonSerializer.Deserialize<MediaManifestDto>(manifestMs.ToArray(), JsonOpts)!;
            }

            if (manifest is null || manifest.SchemaVersion != BackupSchemaVersion)
                throw new DomainValidationException("invalid_backup", "Манифест медиа-бэкапа повреждён", 400);

            items = new List<MediaRestoreItem>(manifest.Files.Count);
            foreach (var entry in manifest.Files)
            {
                var fileEntry = zip.GetEntry($"media/{entry.Id}");
                if (fileEntry is null)
                    throw new DomainValidationException("invalid_backup",
                        $"Файл media/{entry.Id} не найден в архиве", 400);

                await using var fileStream = fileEntry.Open();
                using var ms = new MemoryStream();
                await fileStream.CopyToAsync(ms);

                items.Add(new MediaRestoreItem
                {
                    Id = entry.Id,
                    FileName = entry.FileName,
                    OriginalName = entry.OriginalName,
                    ContentType = entry.ContentType,
                    UploadedBy = entry.UploadedBy,
                    UploadDate = entry.UploadDate,
                    Content = ms.ToArray()
                });
            }
        }
        catch (DomainValidationException) { throw; }
        catch
        {
            throw new DomainValidationException("invalid_backup", "Файл не является валидным медиа-бэкапом", 400);
        }

        await _media.DeleteAllAsync();
        await _media.RestoreManyAsync(items);

        return new BackupSummaryDto(0, 0, 0, items.Count);
    }

    private static void ValidatePages(List<PageDto> pages)
    {
        var slugs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var homeCount = 0;

        foreach (var p in pages)
        {
            if (string.IsNullOrWhiteSpace(p.Slug))
                throw new DomainValidationException("invalid_backup", "Страница без slug в бэкапе", 400);
            if (p.Root is null)
                throw new DomainValidationException("invalid_backup", $"Страница '{p.Slug}' без блочного дерева", 400);
            if (!slugs.Add(p.Slug))
                throw new DomainValidationException("invalid_backup",
                    $"Дублирующийся slug '{p.Slug}' в бэкапе", 400);
            if (p.IsHome) homeCount++;
        }

        if (homeCount > 1)
            throw new DomainValidationException("invalid_backup",
                "Несколько страниц помечены как домашняя (isHome)", 400);
    }

    private static void ValidateForms(List<FormFullDto> forms)
    {
        var ids = new HashSet<string>();
        foreach (var f in forms)
        {
            if (string.IsNullOrWhiteSpace(f.Id))
                throw new DomainValidationException("invalid_backup", "Форма без Id в бэкапе", 400);
            if (!ids.Add(f.Id))
                throw new DomainValidationException("invalid_backup",
                    $"Дублирующийся Id формы '{f.Id}' в бэкапе", 400);
        }
    }
}