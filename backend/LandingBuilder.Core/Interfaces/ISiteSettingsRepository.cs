using LandingBuilder.Core.Models;

namespace LandingBuilder.Core.Interfaces;

public interface ISiteSettingsRepository
{
    Task<SiteSettings?> GetAsync();
    Task<SiteSettings> UpsertAsync(SiteSettings settings);
}