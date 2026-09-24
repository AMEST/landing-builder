namespace LandingBuilder.Shared.DTOs;

public record VirtualHostDto(string Id, string Domain, DateTime CreatedAt, int PagesCount);

public record CreateVirtualHostRequest(string Domain);