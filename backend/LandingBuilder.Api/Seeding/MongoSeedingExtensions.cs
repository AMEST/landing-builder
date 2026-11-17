using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Settings;
using Microsoft.Extensions.Options;

namespace LandingBuilder.Api.Seeding;

public static class MongoSeedingExtensions
{
    public static async Task SeedAdminUserAsync(this IHost host, string[] args)
    {
        using var scope = host.Services.CreateScope();
        var options = scope.ServiceProvider.GetRequiredService<IOptions<AdminSeedOptions>>().Value;
        await scope.ServiceProvider.GetRequiredService<IUserRepository>().InitializeAsync(options.ProtectedAdminId);
        var seeder = scope.ServiceProvider.GetRequiredService<SuperadminSeeder>();
        if (args.Contains("reset-admin"))
            await seeder.ResetAsync();
        else
            await seeder.SeedIfEmptyAsync();
    }
}
