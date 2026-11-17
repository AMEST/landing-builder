namespace LandingBuilder.Api.Services;

public interface IUserAccessAppService
{
    Task EnsureAsync(string? userId, string permission);
}
