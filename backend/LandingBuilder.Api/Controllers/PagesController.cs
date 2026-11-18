using LandingBuilder.Api.Authorization;
using System.Security.Claims;
using LandingBuilder.Api.Services;
using Microsoft.AspNetCore.Authorization;

namespace LandingBuilder.Api.Controllers;

[ApiController]
[Authorize(Policy = UserPermissions.Pages)]
[Route("api/pages")]
public class PagesController : ControllerBase
{
    private readonly IPagesAppService _pages;

    public PagesController(IPagesAppService pages)
    {
        _pages = pages;
    }

    [HttpGet("domain-options")]
    [Authorize(Policy = UserPermissions.DomainOptions)]
    public async Task<ActionResult<List<PageDomainOptionDto>>> DomainOptions()
        => Ok(await _pages.DomainOptionsAsync(CurrentUserId()));

    [HttpGet]
    public async Task<ActionResult<List<PageSummaryDto>>> List()
        => Ok(await _pages.ListAsync(CurrentUserId()));

    [HttpGet("{id}")]
    public async Task<ActionResult<PageDto>> Get(string id)
        => await _pages.GetAsync(CurrentUserId(), id) is { } page ? Ok(page) : NotFound();

    [HttpPost]
    public async Task<ActionResult<PageSummaryDto>> Create([FromBody] CreatePageRequest request)
        => Ok(await _pages.CreateAsync(CurrentUserId(), request));

    [HttpPut("{id}")]
    public async Task<ActionResult<PageSummaryDto>> Update(string id, [FromBody] UpdatePageRequest request)
        => await _pages.UpdateAsync(CurrentUserId(), id, request) is { } page ? Ok(page) : NotFound();

    [HttpPost("{id}/publish")]
    public async Task<ActionResult<PageSummaryDto>> Publish(string id, [FromQuery] long expectedRevision)
        => await _pages.PublishAsync(CurrentUserId(), id, expectedRevision) is { } page ? Ok(page) : NotFound();

    [HttpPost("{id}/unpublish")]
    public async Task<ActionResult<PageSummaryDto>> Unpublish(string id, [FromQuery] long expectedRevision)
        => await _pages.UnpublishAsync(CurrentUserId(), id, expectedRevision) is { } page ? Ok(page) : NotFound();

    [HttpPut("{id}/home")]
    public async Task<ActionResult<PageSummaryDto>> SetHome(string id, [FromQuery] long expectedRevision)
        => await _pages.SetHomeAsync(CurrentUserId(), id, expectedRevision) is { } page ? Ok(page) : NotFound();

    [HttpPost("{id}/duplicate")]
    public async Task<ActionResult<PageSummaryDto>> Duplicate(string id, [FromQuery] long expectedRevision)
        => await _pages.DuplicateAsync(CurrentUserId(), id, expectedRevision) is { } page ? Ok(page) : NotFound();

    [HttpPut("{id}/replace")]
    public async Task<ActionResult<PageSummaryDto>> Replace(string id, [FromBody] ReplacePageRequest request)
        => await _pages.ReplaceAsync(CurrentUserId(), id, request) is { } page ? Ok(page) : NotFound();

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id, [FromQuery] long expectedRevision)
        => await _pages.DeleteAsync(CurrentUserId(), id, expectedRevision) ? NoContent() : NotFound();

    private string CurrentUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
}
