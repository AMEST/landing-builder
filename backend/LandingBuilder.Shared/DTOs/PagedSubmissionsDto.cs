namespace LandingBuilder.Shared.DTOs;

public record PagedSubmissionsDto(IReadOnlyList<SubmissionSummaryDto> Items, long Total, int Page, int PageSize);