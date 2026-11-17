using LandingBuilder.Api.Authorization;
using System.Security.Claims;
using LandingBuilder.Api.Services;
using Microsoft.AspNetCore.Authorization;

namespace LandingBuilder.Api.Controllers;

[ApiController]
[Route("api/settings")]
[Authorize(Policy = UserPermissions.Settings)]
public class SettingsController : ControllerBase
{
    private readonly ISiteSettingsAppService _settings;

    public SettingsController(ISiteSettingsAppService settings)
    {
        _settings = settings;
    }

    [HttpGet]
    public async Task<ActionResult<SiteSettingsDto>> Get()
        => Ok(await _settings.GetAsync(CurrentUserId()));

    [HttpPut]
    public async Task<ActionResult<SiteSettingsDto>> Update([FromBody] SiteSettingsDto dto)
        => Ok(await _settings.UpdateAsync(CurrentUserId(), dto));

    private string CurrentUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
}
