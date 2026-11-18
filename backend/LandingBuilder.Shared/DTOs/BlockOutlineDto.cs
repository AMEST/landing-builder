namespace LandingBuilder.Shared.DTOs;

public record BlockOutlineDto(string Id, string Type, List<BlockOutlineDto> Children);
