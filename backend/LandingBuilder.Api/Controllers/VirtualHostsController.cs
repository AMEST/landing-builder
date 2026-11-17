using LandingBuilder.Api.Authorization;
using System.Security.Claims;
using LandingBuilder.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LandingBuilder.Api.Controllers;

[ApiController]
[Authorize(Policy = UserPermissions.Domains)]
[Route("api/virtual-hosts")]
public class VirtualHostsController : ControllerBase
{
    private readonly IVirtualHostsAppService _virtualHosts;

    public VirtualHostsController(IVirtualHostsAppService virtualHosts)
    {
        _virtualHosts = virtualHosts;
    }

    [HttpGet]
    public async Task<ActionResult<List<VirtualHostDto>>> List()
        => Ok(await _virtualHosts.ListAsync(CurrentUserId()));

    [HttpGet("{id}")]
    public async Task<ActionResult<VirtualHostDto>> Get(string id)
        => await _virtualHosts.GetAsync(CurrentUserId(), id) is { } host ? Ok(host) : NotFound();

    [HttpPost]
    public async Task<ActionResult<VirtualHostDto>> Create([FromBody] CreateVirtualHostRequest request)
        => Ok(await _virtualHosts.CreateAsync(CurrentUserId(), request));

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
        => await _virtualHosts.DeleteAsync(CurrentUserId(), id) ? NoContent() : NotFound();

    private string CurrentUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
}
