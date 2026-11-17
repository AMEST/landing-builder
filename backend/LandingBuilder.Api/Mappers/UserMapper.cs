using LandingBuilder.Core.Models;
using LandingBuilder.Shared.DTOs;
using Riok.Mapperly.Abstractions;

namespace LandingBuilder.Api.Mappers;

[Mapper]
public static partial class UserMapper
{
    [MapperIgnoreSource(nameof(User.PasswordHash))]
    [MapperIgnoreSource(nameof(User.NormalizedLogin))]
    [MapperIgnoreSource(nameof(User.SecurityVersion))]
    public static partial UserDto ToDto(this User user);
}
