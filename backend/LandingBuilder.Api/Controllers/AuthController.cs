using System.Security.Claims;
using LandingBuilder.Api.Authentication;
using LandingBuilder.Api.Authorization;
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
    private readonly IPreferredLanguageService _language;

    public AuthController(IAuthService auth, RateLimiter rateLimiter, IPreferredLanguageService language)
    {
        _auth = auth;
        _rateLimiter = rateLimiter;
        _language = language;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request)
    {
        var login = request.Login?.Trim() ?? "";

        if (!await _rateLimiter.AllowAsync($"login:{ClientIp()}", 5, TimeSpan.FromMinutes(15)))
            return Error("too_many_attempts", "Слишком много попыток входа, повторите позже", "Too many login attempts. Please try again later.", 429);

        var user = await _auth.ValidateCredentialsAsync(login, request.Password ?? "");
        if (user is null)
        {
            // Одинаковый ответ и время, чтобы не палить существование логина.
            return Unauthorized(ErrorDto("invalid_credentials", "Неверный логин или пароль", "Invalid login or password", 401));
        }

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            UserCookieEvents.Principal(user),
            new AuthenticationProperties { IsPersistent = true });

        return Ok(new LoginResponse(user.Id, user.Login, user.Role, UserPermissions.ForRole(user.Role)));
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    public ActionResult<LoginResponse> Me()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(id))
            return Unauthorized();

        var login = User.FindFirstValue(ClaimTypes.Name) ?? "";
        var role = User.FindFirstValue(ClaimTypes.Role) ?? "";
        return Ok(new LoginResponse(id, login, role, UserPermissions.ForRole(role)));
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        if (!await _rateLimiter.AllowAsync($"change-password:{ClientIp()}", 5, TimeSpan.FromMinutes(15)))
            return Error("too_many_attempts", "Слишком много попыток смены пароля, повторите позже", "Too many password-change attempts. Please try again later.", 429);

        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(id))
            return Unauthorized();

        var result = await _auth.ChangePasswordAsync(id, request.CurrentPassword ?? "", request.NewPassword ?? "");
        if (result == PasswordChangeResult.Success)
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return NoContent();
        }
        return result switch
        {
            PasswordChangeResult.WrongCurrentPassword =>
                BadRequest(ErrorDto("wrong_password", "Текущий пароль указан неверно", "The current password is incorrect", 400)),
            PasswordChangeResult.InvalidPassword =>
                BadRequest(ErrorDto("weak_password", "Пароль должен содержать от 8 до 128 символов", "Password must contain 8 to 128 characters", 400)),
            PasswordChangeResult.UserNotFound =>
                NotFound(),
            PasswordChangeResult.Conflict =>
                Conflict(ErrorDto("user_version_conflict", "Пользователь изменён другим запросом", "The user was changed by another request", 409)),
            _ => NoContent()
        };
    }

    private string ClientIp() =>
        HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    private ObjectResult Error(string code, string russianMessage, string englishMessage, int statusCode) =>
        StatusCode(statusCode, ErrorDto(code, russianMessage, englishMessage, statusCode));

    private ApiErrorDto ErrorDto(string code, string russianMessage, string englishMessage, int statusCode) =>
        new(code, _language.Text(russianMessage, englishMessage), statusCode, null);
}
