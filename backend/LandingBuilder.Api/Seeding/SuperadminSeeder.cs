using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;
using LandingBuilder.Core.Services;
using LandingBuilder.Core.Settings;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Scrypt;

namespace LandingBuilder.Api.Seeding;

public class SuperadminSeeder
{
    private readonly IUserRepository _users;
    private readonly ILogger<SuperadminSeeder> _logger;
    private readonly IOptions<AdminSeedOptions> _seedOptions;

    public SuperadminSeeder(
        IUserRepository users,
        ILogger<SuperadminSeeder> logger,
        IOptions<AdminSeedOptions> seedOptions)
    {
        _users = users;
        _logger = logger;
        _seedOptions = seedOptions;
    }

    public async Task SeedIfEmptyAsync()
    {
        if (await _users.HasUsersAsync())
            return;

        var configured = _seedOptions.Value;
        var login = string.IsNullOrWhiteSpace(configured.LoginSeed)
            ? CredentialGenerator.GenerateLogin()
            : configured.LoginSeed;

        var password = string.IsNullOrWhiteSpace(configured.PasswordSeed)
            ? CredentialGenerator.GeneratePassword()
            : configured.PasswordSeed;

        await _users.CreateAsync(new User
        {
            Login = login,
            PasswordHash = new ScryptEncoder().Encode(password),
            Role = "superadmin"
        });

        const string line = "====================================================";
        _logger.LogWarning("{Line}\n  SUPERADMIN CREATED\n  Login:  {Login}\n  Password: {Password}\n  Save these credentials NOW. They won't be shown again.\n{Line}",
            line, login, password, line);
    }

    public async Task ResetAsync()
    {
        var deleted = await _users.DeleteSuperadminsAsync();
        await SeedIfEmptyAsync();
        _logger.LogWarning("Superadmin reset: deleted {Count} old account(s)", deleted);
    }
}