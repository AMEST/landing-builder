namespace LandingBuilder.Shared.DTOs;

public record PageOutlineDto(string PageId, long Revision, BlockOutlineDto Root);
