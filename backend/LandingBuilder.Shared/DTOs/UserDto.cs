namespace LandingBuilder.Shared.DTOs;

public record UserDto(string Id, string Login, string Role, bool IsProtected, bool IsActive, long Revision, DateTime CreatedAt, DateTime UpdatedAt, DateTime? LastLoginAt);
