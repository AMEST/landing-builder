namespace LandingBuilder.Shared.DTOs;

public record PagedUsersDto(List<UserDto> Items, long Total, int Page, int PageSize);
