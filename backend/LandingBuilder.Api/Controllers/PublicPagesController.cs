using System.Security.Claims;
using LandingBuilder.Api.Authorization;
using LandingBuilder.Api.Services;
using Microsoft.AspNetCore.Authorization;

namespace LandingBuilder.Api.Controllers;

[ApiController]
[Route("api/public/pages")]
public class PublicPagesController : ControllerBase
{
    private readonly IPublicPagesAppService _pages;

    public PublicPagesController(IPublicPagesAppService pages)
    {
        _pages = pages;
    }

    [Authorize(Policy = UserPermissions.Pages)]
    [HttpGet("preview/{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PageDto>> Preview(string id)
        => await _pages.PreviewAsync(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty, id) is { } page ? Ok(page) : NotFound();

    [AllowAnonymous]
    [HttpGet("home")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PageDto>> GetHome()
        => await _pages.GetHomeAsync(CurrentHost()) is { } page ? Ok(page) : NotFound();

    [AllowAnonymous]
    [HttpGet("{slug}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PageDto>> GetBySlug(string slug)
        => await _pages.GetBySlugAsync(slug, CurrentHost()) is { } page ? Ok(page) : NotFound();

    private string CurrentHost() =>
        Request.Host.Host ?? string.Empty;
}
