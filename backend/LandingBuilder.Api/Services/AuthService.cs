using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;
using Microsoft.Extensions.Logging;
using Scrypt;

namespace LandingBuilder.Api.Services;

public enum PasswordChangeResult
{
    Success,
    UserNotFound,
    WrongCurrentPassword,
    InvalidPassword,
    Conflict
}

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly ILogger<AuthService> _logger;
    private readonly ScryptEncoder _encoder = new();

    public AuthService(IUserRepository userRepository, ILogger<AuthService> logger)
    {
        _userRepository = userRepository;
        _logger = logger;
    }

    public async Task<User?> ValidateCredentialsAsync(string login, string password)
    {
        if (password.Length > 128) return null;
        var user = await _userRepository.GetByLoginAsync(UserValidation.NormalizeLogin(login));
        if (user is null || !user.IsActive || !UserRoles.All.Contains(user.Role))
            return null;
        if (!_encoder.Compare(password, user.PasswordHash))
            return null;

        var timestamp = DateTime.UtcNow;
        if (!await _userRepository.TouchLastLoginAsync(user.Id, user.SecurityVersion, timestamp))
            return null;
        user.LastLoginAt = timestamp;
        return user;
    }

    public async Task<PasswordChangeResult> ChangePasswordAsync(
        string userId, string currentPassword, string newPassword)
    {
        if (!UserValidation.IsValidPassword(newPassword))
            return PasswordChangeResult.InvalidPassword;

        var user = await _userRepository.GetByIdAsync(userId);
        if (user is null || !user.IsActive || !UserRoles.All.Contains(user.Role))
            return PasswordChangeResult.UserNotFound;
        if (!_encoder.Compare(currentPassword, user.PasswordHash))
            return PasswordChangeResult.WrongCurrentPassword;

        if (await _userRepository.ChangePasswordAsync(user.Id, _encoder.Encode(newPassword), user.Revision) is null)
            return PasswordChangeResult.Conflict;
        _logger.LogInformation("User {UserId} changed their password", userId);
        return PasswordChangeResult.Success;
    }
}

public interface IAuthService
{
    Task<User?> ValidateCredentialsAsync(string login, string password);
    Task<PasswordChangeResult> ChangePasswordAsync(string userId, string currentPassword, string newPassword);
}
