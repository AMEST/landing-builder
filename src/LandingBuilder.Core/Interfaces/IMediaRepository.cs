using LandingBuilder.Core.Models;

namespace LandingBuilder.Core.Interfaces;

public interface IMediaRepository
{
    Task<MediaFile?> GetMetaByIdAsync(string id);
    Task<Stream?> OpenReadByIdAsync(string id);
    Task<MediaFile> SaveAsync(Stream stream, string fileName, string originalName, string contentType, string? uploadedBy);
    Task<IReadOnlyList<MediaFile>> GetAllAsync();
    Task<bool> DeleteAsync(string id);
    Task<byte[]?> ReadAllBytesAsync(string id);
    Task DeleteAllAsync();
    Task RestoreManyAsync(IReadOnlyCollection<MediaRestoreItem> items);
}