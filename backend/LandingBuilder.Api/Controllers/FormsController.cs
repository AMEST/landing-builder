using LandingBuilder.Api.Authorization;
using System.Security.Claims;
using LandingBuilder.Api.Services;
using Microsoft.AspNetCore.Authorization;

namespace LandingBuilder.Api.Controllers;

[ApiController]
[Route("api/forms")]
public class FormsController : ControllerBase
{
    private readonly IFormsAppService _forms;

    public FormsController(IFormsAppService forms)
    {
        _forms = forms;
    }

    [Authorize(Policy = UserPermissions.Forms)]
    [HttpGet]
    public async Task<ActionResult<List<FormDto>>> List()
        => Ok(await _forms.ListAsync(CurrentUserId()));

    [Authorize(Policy = UserPermissions.Forms)]
    [HttpGet("{id}")]
    public async Task<ActionResult<FormFullDto>> Get(string id)
        => await _forms.GetAsync(CurrentUserId(), id) is { } form ? Ok(form) : NotFound();

    [Authorize(Policy = UserPermissions.Forms)]
    [HttpPost]
    public async Task<ActionResult<FormFullDto>> Create([FromBody] FormFullDto request)
        => Ok(await _forms.CreateAsync(CurrentUserId(), request));

    [Authorize(Policy = UserPermissions.Forms)]
    [HttpPut("{id}")]
    public async Task<ActionResult<FormFullDto>> Update(string id, [FromBody] FormFullDto request)
        => await _forms.UpdateAsync(CurrentUserId(), id, request) is { } form ? Ok(form) : NotFound();

    [Authorize(Policy = UserPermissions.Forms)]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
        => await _forms.DeleteAsync(CurrentUserId(), id) ? NoContent() : NotFound();

    [Authorize(Policy = UserPermissions.Submissions)]
    [HttpGet("{id}/submissions")]
    public async Task<ActionResult<PagedSubmissionsDto>> Submissions(
        string id, int page = 1, int pageSize = 50, string? status = null)
        => await _forms.FormSubmissionsAsync(CurrentUserId(), id, page, pageSize, status) is { } result
            ? Ok(result)
            : NotFound();

    [Authorize(Policy = UserPermissions.Submissions)]
    [HttpGet("{id}/submissions/export.csv")]
    public async Task<IActionResult> ExportCsv(string id, string? status = null)
    {
        var result = await _forms.ExportFormCsvAsync(CurrentUserId(), id, status);
        if (result is null) return NotFound();
        return File(result.Content, "text/csv; charset=utf-8", result.FileName);
    }

    private string CurrentUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
}
