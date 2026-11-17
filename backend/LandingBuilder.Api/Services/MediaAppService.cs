using LandingBuilder.Api.Authorization;
using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;
using LandingBuilder.Core.Services;
using LandingBuilder.Core.Settings;
using LandingBuilder.Shared.DTOs;
using Microsoft.Extensions.Options;

namespace LandingBuilder.Api.Services;

public class MediaAppService : IMediaAppService
{
    private readonly IUserAccessAppService _access;
    private readonly IMediaRepository _media;
    private readonly IOptions<MediaOptions> _mediaOptions;
    private readonly IPreferredLanguageService _language;

    public MediaAppService(IMediaRepository media, IOptions<MediaOptions> mediaOptions, IPreferredLanguageService language, IUserAccessAppService access)
    {
        _access = access;
        _media = media;
        _mediaOptions = mediaOptions;
        _language = language;
    }

    public async Task<MediaFileDto> UploadAsync(
        string? userId, Stream stream, string fileName, string originalName, string contentType, long length)
    {
        await _access.EnsureAsync(userId, UserPermissions.Media);
        var options = _mediaOptions.Value;
        var maxBytes = options.MaxSizeMb * 1024L * 1024L;

        if (length == 0)
            throw new DomainValidationException("empty_file", _language.Text("Файл пуст", "The file is empty"));
        if (length > maxBytes)
            throw new DomainValidationException("file_too_large", _language.Text($"Файл больше лимита {options.MaxSizeMb} МБ", $"File exceeds the {options.MaxSizeMb} MB limit"));

        var mime = contentType.Split(';')[0].Trim();
        if (!options.AllowedMime.Contains(mime, StringComparer.OrdinalIgnoreCase))
            throw new DomainValidationException("unsupported_type", _language.Text($"Тип {mime} не разрешён", $"The {mime} file type is not allowed"));

        var safeFileName = Nanoid.Generate() + Path.GetExtension(fileName);
        var meta = await _media.SaveAsync(stream, safeFileName, originalName, contentType, userId);
        return ToDto(meta);
    }

    public async Task<MediaContent?> GetAsync(string id)
    {
        var meta = await _media.GetMetaByIdAsync(id);
        if (meta is null) return null;

        var stream = await _media.OpenReadByIdAsync(id);
        return stream is null ? null : new MediaContent(meta, stream);
    }

    public async Task<MediaFileDto?> GetMetaAsync(string? userId, string id)
    {
        await _access.EnsureAsync(userId, UserPermissions.Media);
        var meta = await _media.GetMetaByIdAsync(id);
        return meta is null ? null : ToDto(meta);
    }

    public async Task<List<MediaFileDto>> ListAsync(string? userId)
    {
        await _access.EnsureAsync(userId, UserPermissions.Media);
        var items = await _media.GetAllAsync();
        return items.Select(ToDto).ToList();
    }

    public async Task<bool> DeleteAsync(string? userId, string id)
    {
        await _access.EnsureAsync(userId, UserPermissions.Media);
        return await _media.DeleteAsync(id);
    }

    private static MediaFileDto ToDto(MediaFile meta) => new(
        meta.Id,
        $"/api/media/{meta.Id}",
        meta.OriginalName,
        meta.ContentType,
        meta.Size,
        meta.UploadDate);
}
