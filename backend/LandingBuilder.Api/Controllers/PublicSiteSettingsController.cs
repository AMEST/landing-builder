using Microsoft.AspNetCore.Authorization;
using LandingBuilder.Api.Services;

namespace LandingBuilder.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/public/settings")]
public class PublicSiteSettingsController : ControllerBase
{
    private readonly ISiteSettingsAppService _settings;

    public PublicSiteSettingsController(ISiteSettingsAppService settings)
    {
        _settings = settings;
    }

    [HttpGet]
    public async Task<ActionResult<PublicSiteSettingsDto>> Get()
        => Ok(await _settings.GetPublicAsync());
}
