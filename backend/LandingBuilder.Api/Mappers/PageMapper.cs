using LandingBuilder.Core.Models;
using LandingBuilder.Shared.DTOs;
using Riok.Mapperly.Abstractions;

namespace LandingBuilder.Api.Mappers;

[Mapper]
public static partial class PageMapper
{
    public static partial PageDto ToDto(this Page page);
    public static partial PageSummaryDto ToSummary(this Page page);
    public static partial BlockDto ToBlockDto(this BlockNode block);
    public static partial BlockNode ToBlockNode(this BlockDto block);
    public static partial Page ToEntity(this PageDto page);
}