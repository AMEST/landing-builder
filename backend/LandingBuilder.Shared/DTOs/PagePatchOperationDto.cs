namespace LandingBuilder.Shared.DTOs;

public record PagePatchOperationDto(string Op, string? BlockId = null, string? ParentId = null, int? Index = null, PagePatchBlockDto? Block = null, Dictionary<string, object>? Props = null, List<string>? Keys = null);
