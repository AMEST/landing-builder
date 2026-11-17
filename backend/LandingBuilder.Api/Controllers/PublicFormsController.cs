using Microsoft.AspNetCore.Authorization;
using LandingBuilder.Api.Services;

namespace LandingBuilder.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/public/forms")]
public class PublicFormsController : ControllerBase
{
    private readonly IFormsAppService _forms;

    public PublicFormsController(IFormsAppService forms)
    {
        _forms = forms;
    }

    [HttpGet("{formId}")]
    public async Task<ActionResult<PublicFormDto>> Get(string formId)
        => await _forms.GetPublicAsync(formId) is { } form ? Ok(form) : NotFound();

    [HttpPost("{formId}/submit")]
    public async Task<ActionResult<SubmitResultDto>> Submit(string formId, [FromBody] Dictionary<string, object> body)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var result = await _forms.SubmitAsync(
            formId,
            body,
            ip,
            Request.Headers.UserAgent.ToString(),
            Request.Headers.Referer.ToString());
        return Ok(result);
    }
}
