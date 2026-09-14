using LandingBuilder.Shared.DTOs;

namespace LandingBuilder.Api.Services;

public interface IMediaAppService
{
    Task<MediaFileDto> UploadAsync(
        string? userId, Stream stream, string fileName, string originalName, string contentType, long length);
    Task<MediaContent?> GetAsync(string id);
    Task<MediaFileDto?> GetMetaAsync(string? userId, string id);
    Task<List<MediaFileDto>> ListAsync(string? userId);
    Task<bool> DeleteAsync(string? userId, string id);
}