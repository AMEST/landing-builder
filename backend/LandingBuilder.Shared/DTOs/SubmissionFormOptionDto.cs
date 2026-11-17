namespace LandingBuilder.Shared.DTOs;

public record SubmissionFormOptionDto(string Id, string Name, List<SubmissionFieldOptionDto> Fields);
