using LandingBuilder.Api.Services;
using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;
using Microsoft.Extensions.Logging.Abstractions;
using Scrypt;

namespace LandingBuilder.Tests.Api.Services;

public class AuthServiceTests
{
    private readonly IUserRepository _users = A.Fake<IUserRepository>();
    private readonly ScryptEncoder _encoder = new();
    private readonly AuthService _sut;

    public AuthServiceTests() => _sut = new AuthService(_users, NullLogger<AuthService>.Instance);

    private User CreateUser(string password, bool isActive = true) => new()
    {
        Id = "u1",
        Login = "admin",
        PasswordHash = _encoder.Encode(password),
        IsActive = isActive
    };

    [Fact]
    public async Task ShouldReturnNull_WhenUserDoesNotExist()
    {
        A.CallTo(() => _users.GetByLoginAsync("admin")).Returns((User?)null);

        (await _sut.ValidateCredentialsAsync("admin", "pass")).Should().BeNull();
    }

    [Fact]
    public async Task ShouldReturnNull_WhenUserIsInactive()
    {
        A.CallTo(() => _users.GetByLoginAsync("admin")).Returns(CreateUser("secret", isActive: false));

        (await _sut.ValidateCredentialsAsync("admin", "secret")).Should().BeNull();
    }

    [Fact]
    public async Task ShouldReturnNull_WhenPasswordIsWrong()
    {
        A.CallTo(() => _users.GetByLoginAsync("admin")).Returns(CreateUser("secret"));

        (await _sut.ValidateCredentialsAsync("admin", "wrong")).Should().BeNull();
    }

    [Fact]
    public async Task ShouldReturnUserAndUpdateLastLogin_WhenCredentialsAreValid()
    {
        var user = CreateUser("secret");
        A.CallTo(() => _users.GetByLoginAsync("admin")).Returns(user);

        var result = await _sut.ValidateCredentialsAsync("admin", "secret");

        result.Should().BeSameAs(user);
        user.LastLoginAt.Should().NotBeNull();
        A.CallTo(() => _users.UpdateAsync(user)).MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task ShouldReturnTooShort_WhenNewPasswordIsBlankOrShort()
    {
        (await _sut.ChangePasswordAsync("u1", "current", "")).Should().Be(PasswordChangeResult.TooShort);
        (await _sut.ChangePasswordAsync("u1", "current", "short")).Should().Be(PasswordChangeResult.TooShort);
        A.CallTo(() => _users.GetByIdAsync(A<string>._)).MustNotHaveHappened();
    }

    [Fact]
    public async Task ShouldReturnUserNotFound_WhenChangingPasswordForMissingUser()
    {
        A.CallTo(() => _users.GetByIdAsync("missing")).Returns((User?)null);

        (await _sut.ChangePasswordAsync("missing", "current", "new-password")).Should()
            .Be(PasswordChangeResult.UserNotFound);
    }

    [Fact]
    public async Task ShouldReturnWrongCurrentPassword_WhenCurrentDoesNotMatch()
    {
        A.CallTo(() => _users.GetByIdAsync("u1")).Returns(CreateUser("secret"));

        (await _sut.ChangePasswordAsync("u1", "wrong", "new-password")).Should()
            .Be(PasswordChangeResult.WrongCurrentPassword);
    }

    [Fact]
    public async Task ShouldUpdateHash_WhenPasswordChangeIsValid()
    {
        var user = CreateUser("secret");
        A.CallTo(() => _users.GetByIdAsync("u1")).Returns(user);

        var result = await _sut.ChangePasswordAsync("u1", "secret", "new-password");

        result.Should().Be(PasswordChangeResult.Success);
        _encoder.Compare("new-password", user.PasswordHash).Should().BeTrue();
        _encoder.Compare("secret", user.PasswordHash).Should().BeFalse();
        A.CallTo(() => _users.UpdateAsync(user)).MustHaveHappenedOnceExactly();
    }
}