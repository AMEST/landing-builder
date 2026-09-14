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
    TooShort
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
        var user = await _userRepository.GetByLoginAsync(login);
        if (user is null || !user.IsActive)
            return null;
        if (!_encoder.Compare(password, user.PasswordHash))
            return null;

        user.LastLoginAt = DateTime.UtcNow;
        await _userRepository.UpdateAsync(user);
        return user;
    }

    public async Task<PasswordChangeResult> ChangePasswordAsync(
        string userId, string currentPassword, string newPassword)
    {
        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 8)
            return PasswordChangeResult.TooShort;

        var user = await _userRepository.GetByIdAsync(userId);
        if (user is null)
            return PasswordChangeResult.UserNotFound;
        if (!_encoder.Compare(currentPassword, user.PasswordHash))
            return PasswordChangeResult.WrongCurrentPassword;

        user.PasswordHash = _encoder.Encode(newPassword);
        await _userRepository.UpdateAsync(user);
        return PasswordChangeResult.Success;
    }
}

public interface IAuthService
{
    Task<User?> ValidateCredentialsAsync(string login, string password);
    Task<PasswordChangeResult> ChangePasswordAsync(string userId, string currentPassword, string newPassword);
}