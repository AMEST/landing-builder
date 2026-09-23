using System.Security.Claims;
using LandingBuilder.Api.Services;
using LandingBuilder.Core.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LandingBuilder.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;
    private readonly RateLimiter _rateLimiter;

    public AuthController(IAuthService auth, RateLimiter rateLimiter)
    {
        _auth = auth;
        _rateLimiter = rateLimiter;
    }

    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request)
    {
        var login = request.Login?.Trim() ?? "";

        if (!await _rateLimiter.AllowAsync($"login:{ClientIp()}", 5, TimeSpan.FromMinutes(15)))
            return TooManyRequests("Слишком много попыток входа, повторите позже");

        var user = await _auth.ValidateCredentialsAsync(login, request.Password ?? "");
        if (user is null)
        {
            // Одинаковый ответ и время, чтобы не палить существование логина.
            return Unauthorized(new ApiErrorDto("invalid_credentials", "Неверный логин или пароль", 401, null));
        }

        var identity = new ClaimsIdentity(
            new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id),
                new Claim(ClaimTypes.Name, user.Login),
                new Claim(ClaimTypes.Role, user.Role),
            },
            CookieAuthenticationDefaults.AuthenticationScheme);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = true });

        return Ok(new LoginResponse(user.Id, user.Login, user.Role));
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return NoContent();
    }

    [HttpGet("me")]
    public ActionResult<LoginResponse> Me()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(id))
            return Unauthorized();

        var login = User.FindFirstValue(ClaimTypes.Name) ?? "";
        var role = User.FindFirstValue(ClaimTypes.Role) ?? "admin";
        return Ok(new LoginResponse(id, login, role));
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        if (!await _rateLimiter.AllowAsync($"change-password:{ClientIp()}", 5, TimeSpan.FromMinutes(15)))
            return TooManyRequests("Слишком много попыток смены пароля, повторите позже");

        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(id))
            return Unauthorized();

        var result = await _auth.ChangePasswordAsync(id, request.CurrentPassword ?? "", request.NewPassword ?? "");
        return result switch
        {
            PasswordChangeResult.WrongCurrentPassword =>
                BadRequest(new ApiErrorDto("wrong_password", "Текущий пароль указан неверно", 400, null)),
            PasswordChangeResult.TooShort =>
                BadRequest(new ApiErrorDto("weak_password", "Новый пароль должен быть не короче 8 символов", 400, null)),
            PasswordChangeResult.UserNotFound =>
                NotFound(new ApiErrorDto("user_not_found", "Пользователь не найден", 404, null)),
            _ => NoContent()
        };
    }

    private string ClientIp() =>
        HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    private ObjectResult TooManyRequests(string message) =>
        StatusCode(StatusCodes.Status429TooManyRequests,
            new ApiErrorDto("too_many_attempts", message, 429, null));
}