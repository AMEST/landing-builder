using LandingBuilder.Core.Models;

namespace LandingBuilder.Api.Services;

public record CsvFileResult(byte[] Content, string FileName);

public record BackupFileResult(byte[] Content, string ContentType, string FileName);

public record MediaContent(MediaFile Meta, System.IO.Stream Stream);