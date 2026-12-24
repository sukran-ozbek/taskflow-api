using FluentAssertions;
using FluentValidation;
using TaskFlow.Application.Auth;
using TaskFlow.Application.Common;

namespace TaskFlow.UnitTests;

public class AuthServiceTests
{
    private readonly TestContext _ctx = new();

    [Fact]
    public async Task Register_stores_lowercased_email_and_hashed_password()
    {
        var sut = _ctx.CreateAuthService();

        var response = await sut.RegisterAsync(new RegisterRequest("  Ada@Example.COM ", "Ada", "secret123"));

        var user = _ctx.Store.Users.Should().ContainSingle().Subject;
        user.Email.Should().Be("ada@example.com");
        user.PasswordHash.Should().NotBe("secret123");
        user.CreatedAtUtc.Should().Be(TestContext.Now);
        response.AccessToken.Should().NotBeNullOrWhiteSpace();
        response.UserId.Should().Be(user.Id);
    }

    [Fact]
    public async Task Register_with_an_email_that_is_already_taken_throws_conflict()
    {
        var sut = _ctx.CreateAuthService();
        await sut.RegisterAsync(new RegisterRequest("ada@example.com", "Ada", "secret123"));

        var act = () => sut.RegisterAsync(new RegisterRequest("ADA@example.com", "Ada 2", "secret456"));

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Theory]
    [InlineData("short1")]       // too short
    [InlineData("onlyletters")]  // no digit
    [InlineData("12345678")]     // no letter
    public async Task Register_rejects_weak_passwords(string password)
    {
        var sut = _ctx.CreateAuthService();

        var act = () => sut.RegisterAsync(new RegisterRequest("ada@example.com", "Ada", password));

        (await act.Should().ThrowAsync<ValidationException>())
            .Which.Errors.Should().Contain(e => e.PropertyName == nameof(RegisterRequest.Password));
        _ctx.Store.Users.Should().BeEmpty();
    }

    [Fact]
    public async Task Login_with_correct_credentials_returns_a_token()
    {
        var sut = _ctx.CreateAuthService();
        await sut.RegisterAsync(new RegisterRequest("ada@example.com", "Ada", "secret123"));

        var response = await sut.LoginAsync(new LoginRequest("Ada@Example.com", "secret123"));

        response.AccessToken.Should().NotBeNullOrWhiteSpace();
        response.ExpiresAtUtc.Should().BeAfter(TestContext.Now);
    }

    [Theory]
    [InlineData("ada@example.com", "wrong-password1")]
    [InlineData("nobody@example.com", "secret123")]
    public async Task Login_with_wrong_password_or_unknown_email_gives_the_same_error(string email, string password)
    {
        var sut = _ctx.CreateAuthService();
        await sut.RegisterAsync(new RegisterRequest("ada@example.com", "Ada", "secret123"));

        var act = () => sut.LoginAsync(new LoginRequest(email, password));

        await act.Should().ThrowAsync<InvalidCredentialsException>();
    }
}
