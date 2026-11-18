using LandingBuilder.Core.Interfaces;
using LandingBuilder.Data.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace LandingBuilder.Data;

public static class DataServiceCollectionExtensions
{
    public static IServiceCollection AddRepositories(this IServiceCollection services)
    {
        services.AddScoped<IPageRepository, PageRepository>();
        services.AddScoped<IMcpSettingsRepository, McpSettingsRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IFormRepository, FormRepository>();
        services.AddScoped<ISubmissionRepository, SubmissionRepository>();
        services.AddScoped<IMediaRepository, MediaRepository>();
        services.AddScoped<ISiteSettingsRepository, SiteSettingsRepository>();
        services.AddScoped<IVirtualHostRepository, VirtualHostRepository>();
        return services;
    }
}