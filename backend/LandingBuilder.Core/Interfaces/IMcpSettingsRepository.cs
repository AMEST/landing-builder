using LandingBuilder.Core.Models;

namespace LandingBuilder.Core.Interfaces;

public interface IMcpSettingsRepository
{
    Task<McpSettings> GetAsync(CancellationToken cancellationToken = default);
    Task<McpSettings?> SetEnabledAsync(bool enabled, string userId, long expectedRevision);
    Task<McpSettings?> SetCredentialAsync(McpSettings credential, string userId, long expectedRevision);
}
