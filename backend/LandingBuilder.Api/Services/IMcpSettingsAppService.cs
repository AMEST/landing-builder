using LandingBuilder.Shared.DTOs;

namespace LandingBuilder.Api.Services;

public interface IMcpSettingsAppService
{
    Task<McpSettingsDto> GetAsync(string userId);
    Task<McpSettingsDto> SetEnabledAsync(string userId, SetMcpEnabledRequest request);
    Task<McpTokenDto> SetTokenAsync(string userId, SetMcpTokenRequest request);
    Task<McpSettingsDto> RevokeAsync(string userId, long expectedRevision);
}
