namespace LandingBuilder.Shared.DTOs;

public record PagedPagesDto(List<PageSummaryDto> Items, long Total, int Page, int PageSize);
