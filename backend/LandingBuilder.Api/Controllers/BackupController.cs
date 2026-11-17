using LandingBuilder.Api.Authorization;
using System.Security.Claims;
using LandingBuilder.Api.Services;
using LandingBuilder.Core.Services;
using LandingBuilder.Shared.DTOs;
using Microsoft.AspNetCore.Authorization;

namespace LandingBuilder.Api.Controllers;

[ApiController]
[Route("api/backup")]
public class BackupController : ControllerBase
{
    private readonly IBackupAppService _backup;
    private readonly IPreferredLanguageService _language;

    public BackupController(IBackupAppService backup, IPreferredLanguageService language)
    {
        _backup = backup;
        _language = language;
    }

    [Authorize(Policy = UserPermissions.ContentBackup)]
    [HttpGet("content")]
    public async Task<IActionResult> ExportContent()
    {
        var result = await _backup.ExportContentAsync(CurrentUserId());
        return File(result.Content, result.ContentType, result.FileName);
    }

    [Authorize(Policy = UserPermissions.ContentBackup)]
    [HttpPost("content")]
    [RequestSizeLimit(50 * 1024 * 1024)]
    public async Task<ActionResult<BackupSummaryDto>> ImportContent(IFormFile file)
    {
        if (file is null || file.Length == 0)
            throw new DomainValidationException("file_required", _language.Text("Файл не загружен", "No file was uploaded"), 400);

        using var ms = new MemoryStream();
        await file.CopyToAsync(ms);
        return Ok(await _backup.ImportContentAsync(CurrentUserId(), ms.ToArray()));
    }

    [Authorize(Policy = UserPermissions.MediaBackup)]
    [HttpGet("media")]
    public async Task<IActionResult> ExportMedia()
    {
        var result = await _backup.ExportMediaAsync(CurrentUserId());
        return File(result.Content, result.ContentType, result.FileName);
    }

    [Authorize(Policy = UserPermissions.MediaBackup)]
    [HttpPost("media")]
    [RequestSizeLimit(300 * 1024 * 1024)]
    public async Task<ActionResult<BackupSummaryDto>> ImportMedia(IFormFile file)
    {
        if (file is null || file.Length == 0)
            throw new DomainValidationException("file_required", _language.Text("Файл не загружен", "No file was uploaded"), 400);

        using var ms = new MemoryStream();
        await file.CopyToAsync(ms);
        return Ok(await _backup.ImportMediaAsync(CurrentUserId(), ms.ToArray()));
    }

    private string CurrentUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
}
