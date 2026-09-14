using LandingBuilder.Core.Models;
using LandingBuilder.Shared.DTOs;
using Riok.Mapperly.Abstractions;

namespace LandingBuilder.Api.Mappers;

[Mapper]
public static partial class SubmissionMapper
{
    [MapProperty("Meta.CreatedAt", nameof(SubmissionSummaryDto.CreatedAt))]
    public static partial SubmissionSummaryDto ToSummary(this Submission submission);
}