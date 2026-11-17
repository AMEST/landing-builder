namespace LandingBuilder.Shared.DTOs;

public record LoginResponse(string Id, string Login, string Role, string[] Permissions);
