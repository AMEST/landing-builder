using System.Security.Claims;
using LandingBuilder.Api.Mcp;
using LandingBuilder.Api.Services;
using LandingBuilder.Core.Models;
using LandingBuilder.Core.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace LandingBuilder.Tests.Api.Mcp;

public class McpToolExecutorTests
{
    [Fact]
    public async Task Should_DenyDirectCall_WhenRoleLacksPermission()
    {
        var sut = Executor(UserRoles.Manager);
        var action = A.Fake<Func<string, Task<object>>>();
        var result = await sut.RunAsync(action, member: "DeleteDomain");
        result.IsError.Should().BeTrue();
        result.StructuredContent!.Value.GetProperty("code").GetString().Should().Be("forbidden");
        A.CallTo(() => action.Invoke(A<string>._)).MustNotHaveHappened();
    }

    [Fact]
    public async Task Should_ProvideStructuredError_WhenOperationFails()
    {
        var sut = Executor(UserRoles.Admin);
        var result = await sut.RunAsync<object>(_ => throw new DomainValidationException("version_conflict", "Reload", 409, new { revision = 8 }), member: "PatchPage");
        result.IsError.Should().BeTrue();
        result.StructuredContent!.Value.GetProperty("code").GetString().Should().Be("version_conflict");
        result.StructuredContent.Value.GetProperty("details").GetProperty("revision").GetInt32().Should().Be(8);
    }

    [Fact]
    public async Task ShouldNot_ExposeExceptionDetails_WhenOperationThrowsUnexpectedly()
    {
        var logger = A.Fake<ILogger<McpToolExecutor>>();
        var sut = Executor(UserRoles.Admin, logger);
        var result = await sut.RunAsync(Fail, member: "UploadMedia");
        result.IsError.Should().BeTrue();
        result.StructuredContent!.Value.GetProperty("code").GetString().Should().Be("internal_error");
        result.StructuredContent.Value.GetRawText().Should().NotContain("private content");

        var log = Fake.GetCalls(logger)
            .Where(call => call.Method.Name == nameof(ILogger.Log) && (LogLevel)call.Arguments[0]! == LogLevel.Error)
            .Should().ContainSingle().Subject;
        log.Arguments[2]!.ToString().Should().Contain("InvalidOperationException").And.Contain("Fail").And.NotContain("private content");
        log.Arguments[3].Should().BeNull();

        static Task<object> Fail(string _) => throw new InvalidOperationException("private content");
    }

    private static McpToolExecutor Executor(string role, ILogger<McpToolExecutor>? logger = null)
    {
        var context = new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity([
                    new(ClaimTypes.NameIdentifier, "owner"),
                    new(ClaimTypes.Role, role),
                    new(McpBearerHandler.TokenIdClaim, "credential")
                ], McpBearerHandler.SchemeName))
            }
        };
        return new McpToolExecutor(context, A.Fake<IUserAccessAppService>(), logger ?? NullLogger<McpToolExecutor>.Instance);
    }
}
