namespace LandingBuilder.Shared.DTOs;

public record MediaManifestEntryDto(
    string Id,
    string FileName,
    string OriginalName,
    string ContentType,
    string? UploadedBy,
    DateTime UploadDate,
    long Size);

public record MediaManifestDto(string SchemaVersion, List<MediaManifestEntryDto> Files);