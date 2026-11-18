using System.Text.Json;

namespace LandingBuilder.Api.Services;

public interface IMcpCatalogAppService
{
    Task<object> GetServerInfoAsync(string userId);
    Task<object> ListBlocksAsync(string userId);
    Task<object> GetBlockCatalogAsync(string userId, IReadOnlyList<string>? types);
    Task<JsonElement> GetPageRecipesAsync(string userId);
}
