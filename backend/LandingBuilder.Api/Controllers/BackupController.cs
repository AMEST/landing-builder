using System.Security.Claims;
using LandingBuilder.Api.Services;
using LandingBuilder.Core.Services;
using LandingBuilder.Shared.DTOs;
using Microsoft.AspNetCore.Authorization;

namespace LandingBuilder.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/backup")]
public class BackupController : ControllerBase
{
    private readonly IBackupAppService _backup;

    public BackupController(IBackupAppService backup)
    {
        _backup = backup;
    }

    [HttpGet("content")]
    public async Task<IActionResult> ExportContent()
    {
        var result = await _backup.ExportContentAsync(CurrentUserId());
        return File(result.Content, result.ContentType, result.FileName);
    }

    [HttpPost("content")]
    [RequestSizeLimit(50 * 1024 * 1024)]
    public async Task<ActionResult<BackupSummaryDto>> ImportContent(IFormFile file)
    {
        if (file is null || file.Length == 0)
            throw new DomainValidationException("file_required", "Файл не загружен", 400);

        using var ms = new MemoryStream();
        await file.CopyToAsync(ms);
        return Ok(await _backup.ImportContentAsync(CurrentUserId(), ms.ToArray()));
    }

    [HttpGet("media")]
    public async Task<IActionResult> ExportMedia()
    {
        var result = await _backup.ExportMediaAsync(CurrentUserId());
        return File(result.Content, result.ContentType, result.FileName);
    }

    [HttpPost("media")]
    [RequestSizeLimit(300 * 1024 * 1024)]
    public async Task<ActionResult<BackupSummaryDto>> ImportMedia(IFormFile file)
    {
        if (file is null || file.Length == 0)
            throw new DomainValidationException("file_required", "Файл не загружен", 400);

        using var ms = new MemoryStream();
        await file.CopyToAsync(ms);
        return Ok(await _backup.ImportMediaAsync(CurrentUserId(), ms.ToArray()));
    }

    private string CurrentUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
}