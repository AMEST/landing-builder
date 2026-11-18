using System.Text.Json;
using LandingBuilder.Core.Services;

namespace LandingBuilder.Api.Mcp;

public sealed class BlockCatalog(IConfiguration configuration, IWebHostEnvironment environment)
{
    private CatalogData? _catalog;
    private readonly SemaphoreSlim _gate = new(1);

    public async Task<CatalogData> GetRequiredAsync() =>
        await GetAsync() ?? throw new DomainValidationException("catalog_unavailable",
            "Build the block catalog with npm run build:mcp-catalog and configure Mcp:CatalogPath.", 409);

    public async Task<CatalogData?> GetAsync()
    {
        if (Volatile.Read(ref _catalog) is { } cached) return cached;
        await _gate.WaitAsync();
        try
        {
            if (_catalog is not null) return _catalog;
            var path = CatalogPath();
            if (path is null) return null;

            await using var stream = File.OpenRead(path);
            using var document = await JsonDocument.ParseAsync(stream);
            var root = document.RootElement;
            if (root.GetProperty("schemaVersion").GetInt32() != 1)
                throw new InvalidDataException("Unsupported block catalog schemaVersion.");

            var version = root.GetProperty("catalogVersion").GetString();
            var blocks = root.GetProperty("blocks").EnumerateArray()
                .ToDictionary(block => block.GetProperty("type").GetString()!, block => block.Clone(), StringComparer.Ordinal);
            if (version is null || version.Length != 64 || !blocks.ContainsKey("section"))
                throw new InvalidDataException("Invalid block catalog metadata.");

            foreach (var block in blocks.Values)
            {
                _ = block.GetProperty("isContainer").GetBoolean();
                _ = block.GetProperty("references").EnumerateObject();
                _ = block.GetProperty("defaultProps").EnumerateObject();
                _ = block.GetProperty("schema").EnumerateObject();
            }

            var recipes = root.GetProperty("recipes");
            _ = recipes.EnumerateArray();
            var loaded = new CatalogData(version, blocks, recipes.Clone());
            Volatile.Write(ref _catalog, loaded);
            return loaded;
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException or JsonException
            or InvalidOperationException or KeyNotFoundException or ArgumentException or FormatException)
        {
            throw new DomainValidationException("catalog_unavailable", "The block catalog is invalid or unreadable.", 409);
        }
        finally
        {
            _gate.Release();
        }
    }

    private string? CatalogPath()
    {
        var root = environment.ContentRootPath;
        if (configuration["Mcp:CatalogPath"] is { Length: > 0 } configured)
        {
            var path = Path.GetFullPath(configured, root);
            return File.Exists(path) ? path : null;
        }

        var repositoryRoot = Path.Combine(root, "..", "..");
        return new[]
        {
            Path.Combine(AppContext.BaseDirectory, "mcp", "block-catalog.json"),
            Path.Combine(root, "frontend", "artifacts", "mcp", "block-catalog.json"),
            Path.Combine(repositoryRoot, "frontend", "artifacts", "mcp", "block-catalog.json"),
            Path.Combine(root, "frontend", "mcp", "block-catalog.json"),
            Path.Combine(repositoryRoot, "frontend", "mcp", "block-catalog.json")
        }.FirstOrDefault(File.Exists);
    }

    public sealed record CatalogData(string Version, IReadOnlyDictionary<string, JsonElement> Blocks, JsonElement Recipes);
}
