using System.Security.Claims;
using LandingBuilder.Api.Authorization;
using LandingBuilder.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace LandingBuilder.Api.Controllers;

[ApiController]
[Authorize(Policy = UserPermissions.Mcp)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("api/settings/mcp")]
public class McpSettingsController(IMcpSettingsAppService settings) : ControllerBase
{
    [HttpGet]
    public Task<McpSettingsDto> Get() => settings.GetAsync(CurrentUserId());

    [HttpPut]
    public Task<McpSettingsDto> SetEnabled(SetMcpEnabledRequest request) =>
        settings.SetEnabledAsync(CurrentUserId(), request);

    [HttpPost("token")]
    public Task<McpTokenDto> SetToken(SetMcpTokenRequest request) =>
        settings.SetTokenAsync(CurrentUserId(), request);

    [HttpDelete("token")]
    public Task<McpSettingsDto> Revoke([FromQuery, BindRequired] long expectedRevision) =>
        settings.RevokeAsync(CurrentUserId(), expectedRevision);

    private string CurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
}
