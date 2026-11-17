using LandingBuilder.Api.Authorization;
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
    private readonly IUserAccessAppService _access;
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private const string BackupSchemaVersion = "1";
    private const int GridFsChunkSize = 261120;

    private readonly IPageRepository _pages;
    private readonly IVirtualHostRepository _virtualHosts;
    private readonly IFormRepository _forms;
    private readonly ISubmissionRepository _submissions;
    private readonly ISiteSettingsRepository _settings;
    private readonly IMediaRepository _media;
    private readonly IOptions<BackupOptions> _opts;
    private readonly IPreferredLanguageService _language;

    public BackupAppService(
        IPageRepository pages,
        IVirtualHostRepository virtualHosts,
        IFormRepository forms,
        ISubmissionRepository submissions,
        ISiteSettingsRepository settings,
        IMediaRepository media,
        IOptions<BackupOptions> opts,
        IPreferredLanguageService language, IUserAccessAppService access)
    {
        _access = access;
        _pages = pages;
        _virtualHosts = virtualHosts;
        _forms = forms;
        _submissions = submissions;
        _settings = settings;
        _media = media;
        _opts = opts;
        _language = language;
    }

    public async Task<BackupFileResult> ExportContentAsync(string userId)
    {
        await _access.EnsureAsync(userId, UserPermissions.ContentBackup);
        var settings = await _settings.GetAsync();
        var pages = await _pages.GetAllAsync();
        var virtualHosts = await _virtualHosts.GetAllAsync();
        var forms = await _forms.GetAllAsync();
        var subs = await _submissions.GetAllAsync();

        var content = new BackupContentDto(
            BackupSchemaVersion,
            DateTime.UtcNow,
            settings?.ToDto(),
            virtualHosts.Select(h => h.ToDto(pages.Count(p => p.Domain == h.Domain))).ToList(),
            pages.Select(p => p.ToDto()).ToList(),
            forms.Select(f => f.ToFullDto()).ToList(),
            subs.Select(s => s.ToBackupDto()).ToList());

        var json = JsonSerializer.SerializeToUtf8Bytes(content, JsonOpts);
        var fileName = $"landing-backup-content-{DateTime.UtcNow:yyyyMMdd-HHmmss}.json";
        return new BackupFileResult(json, "application/json; charset=utf-8", fileName);
    }

    public async Task<BackupSummaryDto> ImportContentAsync(string userId, byte[] content)
    {
        await _access.EnsureAsync(userId, UserPermissions.ContentBackup);
        var maxBytes = _opts.Value.MaxContentMb * 1024L * 1024L;
        if (content.Length > maxBytes)
            throw new DomainValidationException("backup_too_large",
                _language.Text($"Размер бэкапа превышает лимит {_opts.Value.MaxContentMb} МБ", $"Backup exceeds the {_opts.Value.MaxContentMb} MB limit"), 400);

        BackupContentDto dto;
        try { dto = JsonSerializer.Deserialize<BackupContentDto>(content, JsonOpts)!; }
        catch { throw new DomainValidationException("invalid_backup", _language.Text("Файл не является валидным бэкапом", "File is not a valid backup"), 400); }

        if (dto is null)
            throw new DomainValidationException("invalid_backup", _language.Text("Файл бэкапа пуст", "Backup file is empty"), 400);
        if (dto.SchemaVersion != BackupSchemaVersion)
            throw new DomainValidationException("unsupported_backup_version",
                _language.Text($"Версия формата '{dto.SchemaVersion}' не поддерживается (ожидается '{BackupSchemaVersion}')", $"Format version '{dto.SchemaVersion}' is not supported (expected '{BackupSchemaVersion}')"), 400);

        var pageList = dto.Pages ?? new();
        var hostList = dto.VirtualHosts ?? new();
        var formList = dto.Forms ?? new();
        var subList = dto.Submissions ?? new();

        ValidateVirtualHosts(hostList);
        ValidatePages(pageList, hostList);
        ValidateForms(formList);

        var hostEntities = hostList.Select(h =>
        {
            var entity = h.ToEntity();
            // Домены в бэкапе могут быть с регистром/точкой — приводим к канону
            // (валидация выше уже гарантирует валидность).
            entity.Domain = VirtualHostValidator.Normalize(h.Domain)!;
            return entity;
        }).ToList();
        var pageEntities = pageList.Select(p =>
        {
            var entity = p.ToEntity();
            // null/""/пробелы = default-зона. Иначе страница с "domain": "" была бы
            // невидима для запросов default-зоны (Mongo: null матчит отсутствующее поле, "" — нет).
            entity.Domain = VirtualHostValidator.Normalize(p.Domain);
            return entity;
        }).ToList();
        var formEntities = formList.Select(f => f.ToForm()).ToList();
        var subEntities = subList.Select(s => s.ToSubmission()).ToList();

        await _virtualHosts.DeleteAllAsync();
        await _virtualHosts.InsertManyAsync(hostEntities);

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
        await _access.EnsureAsync(userId, UserPermissions.MediaBackup);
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
        await _access.EnsureAsync(userId, UserPermissions.MediaBackup);
        var maxBytes = _opts.Value.MaxMediaMb * 1024L * 1024L;
        if (zipContent.Length > maxBytes)
            throw new DomainValidationException("backup_too_large",
                _language.Text($"Размер бэкапа превышает лимит {_opts.Value.MaxMediaMb} МБ", $"Backup exceeds the {_opts.Value.MaxMediaMb} MB limit"), 400);

        MediaManifestDto manifest;
        List<MediaRestoreItem> items;

        try
        {
            using var archiveStream = new MemoryStream(zipContent, writable: false);
            using var zip = new ZipArchive(archiveStream, ZipArchiveMode.Read);
            var manifestEntry = zip.GetEntry("manifest.json");
            if (manifestEntry is null)
                throw new DomainValidationException("invalid_backup", _language.Text("manifest.json не найден в архиве", "manifest.json was not found in the archive"), 400);

            using (var manifestStream = manifestEntry.Open())
            using (var manifestMs = new MemoryStream())
            {
                await manifestStream.CopyToAsync(manifestMs);
                manifest = JsonSerializer.Deserialize<MediaManifestDto>(manifestMs.ToArray(), JsonOpts)!;
            }

            if (manifest is null || manifest.SchemaVersion != BackupSchemaVersion)
                throw new DomainValidationException("invalid_backup", _language.Text("Манифест медиа-бэкапа повреждён", "Media backup manifest is invalid"), 400);

            items = new List<MediaRestoreItem>(manifest.Files.Count);
            foreach (var entry in manifest.Files)
            {
                var fileEntry = zip.GetEntry($"media/{entry.Id}");
                if (fileEntry is null)
                    throw new DomainValidationException("invalid_backup",
                        _language.Text($"Файл media/{entry.Id} не найден в архиве", $"File media/{entry.Id} was not found in the archive"), 400);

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
            throw new DomainValidationException("invalid_backup", _language.Text("Файл не является валидным медиа-бэкапом", "File is not a valid media backup"), 400);
        }

        await _media.DeleteAllAsync();
        await _media.RestoreManyAsync(items);

        return new BackupSummaryDto(0, 0, 0, items.Count);
    }

    private void ValidateVirtualHosts(List<VirtualHostDto> hosts)
    {
        var domains = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var h in hosts)
        {
            var normalized = VirtualHostValidator.Normalize(h.Domain);
            if (normalized is null || !VirtualHostValidator.IsValid(h.Domain))
                throw new DomainValidationException("invalid_backup",
                    _language.Text($"Некорректный домен virtual host '{h.Domain}' в бэкапе", $"Invalid virtual-host domain '{h.Domain}' in backup"), 400);
            if (!domains.Add(normalized))
                throw new DomainValidationException("invalid_backup",
                    _language.Text($"Дублирующийся виртуальный хост '{normalized}' в бэкапе", $"Duplicate virtual host '{normalized}' in backup"), 400);
        }
    }

    private void ValidatePages(List<PageDto> pages, List<VirtualHostDto> hosts)
    {
        var knownDomains = hosts
            .Select(h => VirtualHostValidator.Normalize(h.Domain))
            .Where(d => d is not null)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var pageKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var homeCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (var p in pages)
        {
            if (string.IsNullOrWhiteSpace(p.Slug))
                throw new DomainValidationException("invalid_backup", _language.Text("Страница без slug в бэкапе", "A page in the backup has no slug"), 400);
            if (p.Root is null)
                throw new DomainValidationException("invalid_backup", _language.Text($"Страница '{p.Slug}' без блочного дерева", $"Page '{p.Slug}' has no block tree"), 400);

            var domain = VirtualHostValidator.Normalize(p.Domain);
            if (domain is not null && !knownDomains.Contains(domain))
                throw new DomainValidationException("invalid_backup",
                    _language.Text($"Страница '{p.Slug}' привязана к незарегистрированному домену '{domain}'", $"Page '{p.Slug}' is assigned to unregistered domain '{domain}'"), 400);

            var key = $"{domain ?? "default"}/{p.Slug}";
            if (!pageKeys.Add(key))
                throw new DomainValidationException("invalid_backup",
                    _language.Text($"Дублирующийся slug '{p.Slug}' в зоне '{domain ?? "default"}' в бэкапе", $"Duplicate slug '{p.Slug}' in zone '{domain ?? "default"}' in backup"), 400);

            var zone = domain ?? "default";
            if (p.IsHome)
                homeCounts[zone] = homeCounts.GetValueOrDefault(zone) + 1;

            if (homeCounts.GetValueOrDefault(zone) > 1)
                throw new DomainValidationException("invalid_backup",
                    _language.Text($"Несколько домашних страниц в зоне '{zone}' в бэкапе", $"Multiple home pages in zone '{zone}' in backup"), 400);
        }
    }

    private void ValidateForms(List<FormFullDto> forms)
    {
        var ids = new HashSet<string>();
        foreach (var f in forms)
        {
            if (string.IsNullOrWhiteSpace(f.Id))
                throw new DomainValidationException("invalid_backup", _language.Text("Форма без Id в бэкапе", "A form in the backup has no ID"), 400);
            if (!ids.Add(f.Id))
                throw new DomainValidationException("invalid_backup",
                    _language.Text($"Дублирующийся Id формы '{f.Id}' в бэкапе", $"Duplicate form ID '{f.Id}' in backup"), 400);
        }
    }
}
