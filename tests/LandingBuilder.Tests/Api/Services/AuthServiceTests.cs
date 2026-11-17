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
    private readonly string _password = Guid.NewGuid().ToString("N");
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        _sut = new(_users, NullLogger<AuthService>.Instance);
        A.CallTo(() => _users.GetByLoginAsync(A<string>._)).Returns((User?)null);
        A.CallTo(() => _users.GetByIdAsync(A<string>._)).Returns((User?)null);
        A.CallTo(() => _users.ChangePasswordAsync(A<string>._, A<string>._, A<long>._)).Returns((User?)null);
        A.CallTo(() => _users.TouchLastLoginAsync(A<string>._, A<long>._, A<DateTime>._)).Returns(true);
    }

    private User User() => new() { Id = "u1", Login = "person", NormalizedLogin = "person",
        Role = UserRoles.Manager, PasswordHash = _encoder.Encode(_password) };

    [Fact]
    public async Task Should_ReturnNull_WhenUserDoesNotExist() =>
        (await _sut.ValidateCredentialsAsync("missing", _password)).Should().BeNull();

    [Fact]
    public async Task Should_ReturnNull_WhenUserIsInactiveOrRoleIsUnknown()
    {
        var user = User();
        user.IsActive = false;
        A.CallTo(() => _users.GetByLoginAsync("person")).Returns(user);
        (await _sut.ValidateCredentialsAsync("person", _password)).Should().BeNull();
        user.IsActive = true;
        user.Role = "superadmin";
        (await _sut.ValidateCredentialsAsync("person", _password)).Should().BeNull();
    }

    [Fact]
    public async Task Should_ReturnNull_WhenPasswordIsWrong()
    {
        A.CallTo(() => _users.GetByLoginAsync("person")).Returns(User());
        (await _sut.ValidateCredentialsAsync("person", "wrong")).Should().BeNull();
    }

    [Fact]
    public async Task Should_NormalizeLoginAndOnlyTouchLastLogin_WhenCredentialsAreValid()
    {
        var user = User();
        A.CallTo(() => _users.GetByLoginAsync("person")).Returns(user);
        (await _sut.ValidateCredentialsAsync(" PERSON ", _password)).Should().BeSameAs(user);
        user.LastLoginAt.Should().NotBeNull();
        A.CallTo(() => _users.TouchLastLoginAsync(user.Id, user.SecurityVersion, A<DateTime>._))
            .MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task ShouldNot_AuthenticateStaleUser_WhenSecurityVersionChangesDuringLogin()
    {
        A.CallTo(() => _users.GetByLoginAsync("person")).Returns(User());
        A.CallTo(() => _users.TouchLastLoginAsync(A<string>._, A<long>._, A<DateTime>._)).Returns(false);
        (await _sut.ValidateCredentialsAsync("person", _password)).Should().BeNull();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    [InlineData(129)]
    public async Task Should_ReturnWeakPassword_WhenNewPasswordLengthIsInvalid(int length)
    {
        (await _sut.ChangePasswordAsync("u1", _password, new string('x', length)))
            .Should().Be(PasswordChangeResult.InvalidPassword);
        A.CallTo(() => _users.GetByIdAsync(A<string>._)).MustNotHaveHappened();
    }

    [Fact]
    public async Task Should_ReturnMissing_WhenPasswordTargetDoesNotExist() =>
        (await _sut.ChangePasswordAsync("u1", _password, Guid.NewGuid().ToString("N")))
            .Should().Be(PasswordChangeResult.UserNotFound);

    [Fact]
    public async Task Should_ReturnWrongPassword_WhenCurrentPasswordIsWrong()
    {
        A.CallTo(() => _users.GetByIdAsync("u1")).Returns(User());
        (await _sut.ChangePasswordAsync("u1", "wrong", Guid.NewGuid().ToString("N")))
            .Should().Be(PasswordChangeResult.WrongCurrentPassword);
    }

    [Fact]
    public async Task Should_WriteNewHashWithRevision_WhenPasswordChangeIsValid()
    {
        var user = User();
        var password = Guid.NewGuid().ToString("N");
        A.CallTo(() => _users.GetByIdAsync("u1")).Returns(user);
        A.CallTo(() => _users.ChangePasswordAsync("u1", A<string>._, user.Revision)).Returns(user);
        (await _sut.ChangePasswordAsync("u1", _password, password)).Should().Be(PasswordChangeResult.Success);
        A.CallTo(() => _users.ChangePasswordAsync("u1", A<string>.That.Matches(hash => _encoder.Compare(password, hash)), user.Revision))
            .MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task Should_ReturnConflict_WhenPasswordChangesConcurrently()
    {
        A.CallTo(() => _users.GetByIdAsync("u1")).Returns(User());
        (await _sut.ChangePasswordAsync("u1", _password, Guid.NewGuid().ToString("N")))
            .Should().Be(PasswordChangeResult.Conflict);
    }
}
