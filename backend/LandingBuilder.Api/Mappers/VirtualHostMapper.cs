using LandingBuilder.Core.Models;
using LandingBuilder.Shared.DTOs;

namespace LandingBuilder.Api.Mappers;

public static class VirtualHostMapper
{
    public static VirtualHostDto ToDto(this VirtualHost host, int pagesCount) =>
        new(host.Id, host.Domain, host.CreatedAt, pagesCount);

    public static VirtualHost ToEntity(this VirtualHostDto dto) => new()
    {
        Id = dto.Id,
        Domain = dto.Domain,
        CreatedAt = dto.CreatedAt
    };
}