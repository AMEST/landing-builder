using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Security.Claims;
using System.Text.Json;
using LandingBuilder.Api.Services;
using LandingBuilder.Core.Services;
using ModelContextProtocol.Protocol;
using MongoDB.Bson;

namespace LandingBuilder.Api.Mcp;

public sealed class McpToolExecutor(IHttpContextAccessor context, IUserAccessAppService access, ILogger<McpToolExecutor> logger)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<CallToolResult> RunAsync<T>(Func<string, Task<T>> action, string? entityId = null,
        [CallerMemberName] string member = "")
    {
        var start = Stopwatch.GetTimestamp();
        var user = context.HttpContext?.User;
        var userId = user?.FindFirstValue(ClaimTypes.NameIdentifier);
        var tokenId = user?.FindFirstValue(McpBearerHandler.TokenIdClaim);
        var role = user?.FindFirstValue(ClaimTypes.Role);
        var tool = JsonNamingPolicy.SnakeCaseLower.ConvertName(member);
        var outcome = "ok";
        var auditedId = ObjectId.TryParse(entityId, out _) ? entityId : null;
        try
        {
            if (userId is null || tokenId is null || !McpToolPermissions.Allows(tool, role))
                return Fail("forbidden", "Insufficient permissions.");
            if (McpToolPermissions.ForTool(tool) is { } permission)
                await access.EnsureAsync(userId, permission);

            var value = await action(userId);
            if (value is null || value is false) return Fail("not_found", "The requested entity was not found.");
            var result = JsonSerializer.SerializeToElement(value, Json);
            if (result.ValueKind != JsonValueKind.Object)
                result = JsonSerializer.SerializeToElement(new { result }, Json);
            auditedId ??= ReadId(result);
            return ToResult(result);
        }
        catch (DomainValidationException error)
        {
            return Fail(error.Code, error.Message, error.Details);
        }
        catch (OperationCanceledException) when (context.HttpContext?.RequestAborted.IsCancellationRequested == true)
        {
            outcome = "cancelled";
            throw;
        }
        catch (Exception error)
        {
            logger.LogError("MCP tool {Tool} failed with {ExceptionType} in request {TraceId}. {StackTrace}",
                tool, error.GetType().Name, context.HttpContext?.TraceIdentifier, new StackTrace(error, false).ToString());
            return Fail("internal_error", "The operation could not be completed.");
        }
        finally
        {
            logger.LogInformation("MCP {Tool} by {UserId} with {TokenId} on {EntityId}: {Outcome} in {DurationMs} ms",
                tool, userId, tokenId, auditedId, outcome, Stopwatch.GetElapsedTime(start).TotalMilliseconds);
        }

        CallToolResult Fail(string code, string message, object? details = null)
        {
            outcome = code;
            return ToResult(JsonSerializer.SerializeToElement(new { code, message, details }, Json), true);
        }
    }

    internal static string RequireId(string id)
    {
        if (!ObjectId.TryParse(id, out _))
            throw new DomainValidationException("not_found", "The requested entity was not found.", 404);
        return id;
    }

    internal static object? Deleted(bool deleted, string id) => deleted ? new { id, deleted = true } : null;

    private static CallToolResult ToResult(JsonElement value, bool isError = false) => new()
    {
        IsError = isError,
        StructuredContent = value,
        Content = [new TextContentBlock { Text = value.GetRawText() }]
    };

    private static string? ReadId(JsonElement value)
    {
        foreach (var name in new[] { "id", "mediaId" })
            if (value.TryGetProperty(name, out var field) && field.ValueKind == JsonValueKind.String && ObjectId.TryParse(field.GetString(), out _))
                return field.GetString();
        if (value.TryGetProperty("page", out var page) && page.ValueKind == JsonValueKind.Object)
            return ReadId(page);
        return null;
    }
}
