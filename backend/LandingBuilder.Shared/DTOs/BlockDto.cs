namespace LandingBuilder.Shared.DTOs;

public record BlockDto(string Id, string Type, Dictionary<string, object> Props, List<BlockDto>? Children = null);