using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;
using LandingBuilder.Core.Services;
using LandingBuilder.Core.Settings;
using LandingBuilder.Shared.DTOs;
using Microsoft.Extensions.Options;

namespace LandingBuilder.Api.Services;

public class MediaAppService : IMediaAppService
{
    private readonly IMediaRepository _media;
    private readonly IOptions<MediaOptions> _mediaOptions;

    public MediaAppService(IMediaRepository media, IOptions<MediaOptions> mediaOptions)
    {
        _media = media;
        _mediaOptions = mediaOptions;
    }

    public async Task<MediaFileDto> UploadAsync(
        string? userId, Stream stream, string fileName, string originalName, string contentType, long length)
    {
        var options = _mediaOptions.Value;
        var maxBytes = options.MaxSizeMb * 1024L * 1024L;

        if (length == 0)
            throw new DomainValidationException("empty_file", "Файл пуст");
        if (length > maxBytes)
            throw new DomainValidationException("file_too_large", $"Файл больше лимита {options.MaxSizeMb} МБ");

        var mime = contentType.Split(';')[0].Trim();
        if (!options.AllowedMime.Contains(mime, StringComparer.OrdinalIgnoreCase))
            throw new DomainValidationException("unsupported_type", $"Тип {mime} не разрешён");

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
        var meta = await _media.GetMetaByIdAsync(id);
        return meta is null ? null : ToDto(meta);
    }

    public async Task<List<MediaFileDto>> ListAsync(string? userId)
    {
        var items = await _media.GetAllAsync();
        return items.Select(ToDto).ToList();
    }

    public async Task<bool> DeleteAsync(string? userId, string id) =>
        await _media.DeleteAsync(id);

    private static MediaFileDto ToDto(MediaFile meta) => new(
        meta.Id,
        $"/api/media/{meta.Id}",
        meta.OriginalName,
        meta.ContentType,
        meta.Size,
        meta.UploadDate);
}