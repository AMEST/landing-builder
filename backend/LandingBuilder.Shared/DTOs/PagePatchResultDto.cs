namespace LandingBuilder.Shared.DTOs;

public record PagePatchResultDto(PageSummaryDto Page, List<string> AffectedBlockIds);
