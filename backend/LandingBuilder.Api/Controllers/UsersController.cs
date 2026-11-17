using System.Security.Claims;
using LandingBuilder.Api.Authorization;
using LandingBuilder.Api.Services;
using Microsoft.AspNetCore.Authorization;

namespace LandingBuilder.Api.Controllers;

[ApiController]
[Authorize(Policy = UserPermissions.Users)]
[Route("api/users")]
public class UsersController(IUsersAppService users) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedUsersDto>> List(string? search = null, string? role = null, int page = 1, int pageSize = 50) =>
        Ok(await users.ListAsync(CurrentUserId(), search, role, page, pageSize));

    [HttpGet("{id}")]
    public async Task<ActionResult<UserDto>> Get(string id) =>
        await users.GetAsync(CurrentUserId(), id) is { } user ? Ok(user) : NotFound();

    [HttpPost]
    public async Task<ActionResult<UserDto>> Create(CreateUserRequest request)
    {
        var user = await users.CreateAsync(CurrentUserId(), request);
        return CreatedAtAction(nameof(Get), new { id = user.Id }, user);
    }

    [HttpPatch("{id}/role")]
    public async Task<ActionResult<UserDto>> ChangeRole(string id, ChangeUserRoleRequest request) =>
        await users.ChangeRoleAsync(CurrentUserId(), id, request) is { } user ? Ok(user) : NotFound();

    [HttpPost("{id}/password")]
    public async Task<IActionResult> SetPassword(string id, SetUserPasswordRequest request) =>
        await users.SetPasswordAsync(CurrentUserId(), id, request) ? NoContent() : NotFound();

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id, [FromQuery] long expectedRevision) =>
        await users.DeleteAsync(CurrentUserId(), id, expectedRevision) ? NoContent() : NotFound();

    private string CurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
}
