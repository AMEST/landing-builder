using LandingBuilder.Api.Services;
using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;
using LandingBuilder.Core.Services;
using LandingBuilder.Core.Settings;
using Microsoft.Extensions.Options;
using Scrypt;

namespace LandingBuilder.Api.Seeding;

public class SuperadminSeeder(
    IUserRepository users, ILogger<SuperadminSeeder> logger,
    IOptions<AdminSeedOptions> seedOptions, IPreferredLanguageService language)
{
    public async Task SeedIfEmptyAsync()
    {
        if (await users.HasUsersAsync()) return;
        var configured = seedOptions.Value;
        var generateLogin = string.IsNullOrWhiteSpace(configured.LoginSeed);
        var generatePassword = string.IsNullOrWhiteSpace(configured.PasswordSeed);
        var login = UserValidation.NormalizeLogin(generateLogin ? CredentialGenerator.GenerateLogin() : configured.LoginSeed);
        var password = generatePassword ? CredentialGenerator.GeneratePassword() : configured.PasswordSeed;
        UserValidation.EnsureLogin(login, language);
        UserValidation.EnsurePassword(password, language);
        var created = await users.CreateAsync(new User
        {
            Login = login, NormalizedLogin = login, Role = UserRoles.Admin, IsProtected = true,
            PasswordHash = new ScryptEncoder().Encode(password)
        });
        if (created is null && await users.GetProtectedAsync() is null)
            throw new InvalidOperationException("Initial administrator creation conflicted with an existing account.");
        if (created is not null)
        {
            logger.LogInformation("Protected administrator {UserId} created", created.Id);
            // Explicit bootstrap exception: reveal generated credentials only after the winning insert.
            if (generateLogin || generatePassword)
            {
                const string line = "====================================================";
                logger.LogWarning("{Line}\n  SUPERADMIN CREATED (protected admin)\n  User ID: {UserId}\n  Login: {Login}\n  Password: {Password}\n  Save the generated credentials now. They will not be shown again.\n  You can change the password after signing in.\n{Line}",
                    line, created.Id, created.Login,
                    generatePassword ? password : "[supplied via AdminSeed:PasswordSeed]", line);
            }
        }
    }

    public async Task ResetAsync()
    {
        var user = await users.GetProtectedAsync()
            ?? throw new InvalidOperationException("No protected administrator exists. Complete user migration before recovery.");
        UserValidation.EnsurePassword(seedOptions.Value.PasswordSeed, language);
        if (await users.ChangePasswordAsync(user.Id, new ScryptEncoder().Encode(seedOptions.Value.PasswordSeed), user.Revision) is null)
            throw new InvalidOperationException("The administrator changed during recovery. Retry the recovery operation.");
        logger.LogInformation("Protected administrator {UserId} password recovered", user.Id);
    }
}
