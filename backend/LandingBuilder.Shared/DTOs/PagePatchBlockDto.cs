namespace LandingBuilder.Shared.DTOs;

public record PagePatchBlockDto(string Type, Dictionary<string, object>? Props = null, string? Id = null, List<PagePatchBlockDto>? Children = null);
