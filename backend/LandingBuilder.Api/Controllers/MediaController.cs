using LandingBuilder.Api.Authorization;
using System.Net.Http.Headers;
using System.Security.Claims;
using LandingBuilder.Api.Services;
using Microsoft.AspNetCore.Authorization;

namespace LandingBuilder.Api.Controllers;

[ApiController]
[Route("api/media")]
public class MediaController : ControllerBase
{
    private readonly IMediaAppService _media;

    public MediaController(IMediaAppService media)
    {
        _media = media;
    }

    [HttpPost]
    [Authorize(Policy = UserPermissions.Media)]
    public async Task<ActionResult<MediaFileDto>> Upload(IFormFile file)
    {
        var uploadedBy = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var meta = await _media.UploadAsync(
            uploadedBy,
            file.OpenReadStream(),
            file.FileName,
            file.FileName,
            file.ContentType ?? string.Empty,
            file.Length);
        return Ok(meta);
    }

    [AllowAnonymous]
    [HttpGet("{id}")]
    public async Task<IActionResult> Get(string id)
    {
        var content = await _media.GetAsync(id);
        if (content is null) return NotFound();

        Response.Headers.ContentDisposition =
            new ContentDispositionHeaderValue("inline") { FileName = content.Meta.OriginalName }.ToString();
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(content.Stream, content.Meta.ContentType);
    }

    [HttpGet("{id}/meta")]
    [Authorize(Policy = UserPermissions.Media)]
    public async Task<ActionResult<MediaFileDto>> GetMeta(string id)
        => await _media.GetMetaAsync(CurrentUserId(), id) is { } meta ? Ok(meta) : NotFound();

    [HttpGet]
    [Authorize(Policy = UserPermissions.Media)]
    public async Task<ActionResult<List<MediaFileDto>>> List()
        => Ok(await _media.ListAsync(CurrentUserId()));

    [HttpDelete("{id}")]
    [Authorize(Policy = UserPermissions.Media)]
    public async Task<IActionResult> Delete(string id)
        => await _media.DeleteAsync(CurrentUserId(), id) ? NoContent() : NotFound();

    private string CurrentUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
}
