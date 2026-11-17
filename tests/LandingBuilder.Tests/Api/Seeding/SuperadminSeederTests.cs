using LandingBuilder.Api.Seeding;
using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;
using LandingBuilder.Core.Services;
using LandingBuilder.Core.Settings;
using LandingBuilder.Tests.Api.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Scrypt;

namespace LandingBuilder.Tests.Api.Seeding;

public class SuperadminSeederTests
{
    private readonly IUserRepository _users = A.Fake<IUserRepository>();
    private readonly ILogger<SuperadminSeeder> _logger = A.Fake<ILogger<SuperadminSeeder>>();
    private readonly string _password = Guid.NewGuid().ToString("N");
    private readonly string _login = "seed_" + Guid.NewGuid().ToString("N")[..8];
    private User? _created;

    public SuperadminSeederTests()
    {
        A.CallTo(() => _users.HasUsersAsync()).ReturnsLazily(() => Task.FromResult(_created is not null));
        A.CallTo(() => _users.CreateAsync(A<User>._)).ReturnsLazily((User user) =>
        {
            user.Id = "generated-user-id";
            _created = user;
            return Task.FromResult<User?>(user);
        });
    }

    private SuperadminSeeder Sut(string? password = null, string? login = null) =>
        new(_users, _logger, Options.Create(new AdminSeedOptions { LoginSeed = login ?? _login, PasswordSeed = password ?? _password }),
            TestLanguage.EnglishPreferred());

    private string Logs() => string.Join("\n", Fake.GetCalls(_logger)
        .Where(call => call.Method.Name == nameof(ILogger.Log))
        .Select(call => call.Arguments[2]?.ToString()));

    private List<(string Login, string Password)> BootstrapCredentials() => Fake.GetCalls(_logger)
        .Where(call => call.Method.Name == nameof(ILogger.Log))
        .Select(call => call.Arguments[2] as IEnumerable<KeyValuePair<string, object?>>)
        .Where(state => state?.Any(pair => pair.Key == "Login") == true)
        .Select(state => (
            (string)state!.First(pair => pair.Key == "Login").Value!,
            (string)state!.First(pair => pair.Key == "Password").Value!))
        .ToList();

    [Fact]
    public async Task Should_CreateProtectedAdminWithoutLoggingCredentials_WhenDatabaseIsEmpty()
    {
        await Sut(login: "  " + _login.ToUpperInvariant() + "  ").SeedIfEmptyAsync();
        _created!.Role.Should().Be(UserRoles.Admin);
        _created.IsProtected.Should().BeTrue();
        _created.NormalizedLogin.Should().Be(_login);
        _created.Login.Should().Be(_login);
        new ScryptEncoder().Compare(_password, _created.PasswordHash).Should().BeTrue();
        Logs().Should().NotContain(_password).And.NotContain(_login).And.NotContain(_created.PasswordHash);
        BootstrapCredentials().Should().BeEmpty();
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task Should_GenerateMissingValuesAndLogCreatedCredentials_WhenConfigurationIsPartialOrEmpty(
        bool hasLogin, bool hasPassword)
    {
        await Sut(password: hasPassword ? _password : "", login: hasLogin ? _login : "").SeedIfEmptyAsync();
        _created!.Role.Should().Be(UserRoles.Admin);
        _created.IsProtected.Should().BeTrue();
        _created.IsActive.Should().BeTrue();
        _created.NormalizedLogin.Should().Be(_created.Login);
        if (hasLogin) _created.Login.Should().Be(_login);
        else _created.Login.Should().MatchRegex("^admin_[a-z]+$");
        var credentials = BootstrapCredentials().Should().ContainSingle().Subject;
        credentials.Login.Should().Be(_created.Login);
        if (hasPassword)
        {
            credentials.Password.Should().Be("[supplied via AdminSeed:PasswordSeed]");
            Logs().Should().NotContain(_password);
            new ScryptEncoder().Compare(_password, _created.PasswordHash).Should().BeTrue();
        }
        else
        {
            credentials.Password.Should().MatchRegex("^[a-f0-9]{48}$");
            new ScryptEncoder().Compare(credentials.Password, _created.PasswordHash).Should().BeTrue();
        }
        Logs().Should().Contain("SUPERADMIN CREATED").And.NotContain(_created.PasswordHash);
    }

    [Fact]
    public async Task Should_LogGeneratedCredentialsOnce_WhenSeedingRunsAgain()
    {
        await Sut(password: "", login: "").SeedIfEmptyAsync();
        var credentials = BootstrapCredentials().Should().ContainSingle().Subject;
        await Sut(password: "", login: "").SeedIfEmptyAsync();
        BootstrapCredentials().Should().ContainSingle().Which.Should().Be(credentials);
        A.CallTo(() => _users.CreateAsync(A<User>._)).MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task ShouldNot_LogGeneratedCredentials_WhenAnotherStartupCreatesTheAdmin()
    {
        A.CallTo(() => _users.CreateAsync(A<User>._)).Returns(Task.FromResult<User?>(null));
        A.CallTo(() => _users.GetProtectedAsync()).Returns(new User { IsProtected = true, Role = UserRoles.Admin });
        await Sut(password: "", login: "").SeedIfEmptyAsync();
        Logs().Should().BeEmpty();
    }

    [Fact]
    public async Task ShouldThrow_ConflictWithoutLoggingCredentials_WhenCreationFailsWithoutProtectedAdmin()
    {
        A.CallTo(() => _users.CreateAsync(A<User>._)).Returns(Task.FromResult<User?>(null));
        A.CallTo(() => _users.GetProtectedAsync()).Returns(Task.FromResult<User?>(null));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Sut(password: "", login: "").SeedIfEmptyAsync());
        Logs().Should().BeEmpty();
    }

    [Fact]
    public async Task ShouldNot_ModifyAccounts_WhenUsersAlreadyExist()
    {
        A.CallTo(() => _users.HasUsersAsync()).Returns(true);
        await Sut(password: "", login: "").SeedIfEmptyAsync();
        A.CallTo(() => _users.CreateAsync(A<User>._)).MustNotHaveHappened();
        Logs().Should().BeEmpty();
    }

    [Theory]
    [InlineData("bad login", "")]
    [InlineData("", "short")]
    public async Task ShouldThrow_ValidationErrorWithoutLoggingCredentials_WhenConfiguredValueIsInvalid(
        string login, string password)
    {
        await Assert.ThrowsAsync<DomainValidationException>(() => Sut(password: password, login: login).SeedIfEmptyAsync());
        A.CallTo(() => _users.CreateAsync(A<User>._)).MustNotHaveHappened();
        Logs().Should().BeEmpty();
    }

    [Fact]
    public async Task Should_UpdateProtectedAccountInPlace_WhenRecoveringWithOtherUsersPresent()
    {
        var original = new User { Id = "original", Role = UserRoles.Admin, IsProtected = true, Revision = 7 };
        A.CallTo(() => _users.GetProtectedAsync()).Returns(original);
        A.CallTo(() => _users.ChangePasswordAsync(original.Id, A<string>._, 7)).Returns(original);
        await Sut().ResetAsync();
        A.CallTo(() => _users.ChangePasswordAsync(original.Id,
            A<string>.That.Matches(hash => new ScryptEncoder().Compare(_password, hash)), 7)).MustHaveHappenedOnceExactly();
        A.CallTo(() => _users.CreateAsync(A<User>._)).MustNotHaveHappened();
        original.Id.Should().Be("original");
        original.IsProtected.Should().BeTrue();
        Logs().Should().NotContain(_password).And.NotContain("SUPERADMIN CREATED");
    }

    [Fact]
    public async Task ShouldThrow_ValidationError_WhenRecoveryPasswordIsMissing()
    {
        A.CallTo(() => _users.GetProtectedAsync()).Returns(new User { IsProtected = true, Role = UserRoles.Admin });
        await Assert.ThrowsAsync<DomainValidationException>(() => Sut(password: "").ResetAsync());
        A.CallTo(() => _users.ChangePasswordAsync(A<string>._, A<string>._, A<long>._)).MustNotHaveHappened();
        Logs().Should().BeEmpty();
    }
}
