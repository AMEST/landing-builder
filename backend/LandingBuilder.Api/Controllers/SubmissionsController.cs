using LandingBuilder.Api.Authorization;
using System.Security.Claims;
using LandingBuilder.Api.Services;
using Microsoft.AspNetCore.Authorization;

namespace LandingBuilder.Api.Controllers;

[ApiController]
[Authorize(Policy = UserPermissions.Submissions)]
[Route("api/submissions")]
public class SubmissionsController : ControllerBase
{
    private readonly ISubmissionsAppService _submissions;

    public SubmissionsController(ISubmissionsAppService submissions)
    {
        _submissions = submissions;
    }

    [HttpGet("form-options")]
    [Authorize(Policy = UserPermissions.FormOptions)]
    public async Task<ActionResult<List<SubmissionFormOptionDto>>> FormOptions()
        => Ok(await _submissions.FormOptionsAsync(CurrentUserId()));

    [HttpGet]
    public async Task<ActionResult<PagedSubmissionsDto>> List(
        string? formId = null, string? status = null, DateTime? from = null, DateTime? to = null,
        int page = 1, int pageSize = 50)
        => Ok(await _submissions.ListAsync(CurrentUserId(), formId, status, from, to, page, pageSize));

    [HttpGet("export.csv")]
    public async Task<IActionResult> ExportCsv(string? formId = null, string? status = null)
    {
        var result = await _submissions.ExportCsvAsync(CurrentUserId(), formId, status);
        return File(result.Content, "text/csv; charset=utf-8", result.FileName);
    }

    [HttpPatch("{id}")]
    public async Task<ActionResult<SubmissionSummaryDto>> Patch(string id, [FromBody] SubmissionPatchRequest request)
        => await _submissions.PatchAsync(CurrentUserId(), id, request) is { } sub ? Ok(sub) : NotFound();

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
        => await _submissions.DeleteAsync(CurrentUserId(), id) ? NoContent() : NotFound();

    private string CurrentUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
}
