namespace LandingBuilder.Shared.DTOs;

public record MediaFileDto(string Id, string Url, string OriginalName, string ContentType, long Size, DateTime UploadDate);