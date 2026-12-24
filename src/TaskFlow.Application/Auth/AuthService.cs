using FluentValidation;
using TaskFlow.Application.Abstractions;
using TaskFlow.Application.Common;
using TaskFlow.Domain.Entities;

namespace TaskFlow.Application.Auth;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default);
}

public sealed class AuthService(
    IUserRepository users,
    IPasswordHasher passwordHasher,
    ITokenService tokenService,
    IClock clock,
    IValidator<RegisterRequest> registerValidator,
    IValidator<LoginRequest> loginValidator) : IAuthService
{
    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        await registerValidator.ValidateAndThrowAsync(request, ct);

        var email = NormalizeEmail(request.Email);
        if (await users.EmailExistsAsync(email, ct))
        {
            throw new ConflictException("An account with this e-mail already exists.");
        }

        var user = new User
        {
            Email = email,
            DisplayName = request.DisplayName.Trim(),
            CreatedAtUtc = clock.UtcNow
        };
        user.PasswordHash = passwordHasher.Hash(user, request.Password);

        await users.AddAsync(user, ct);
        await users.SaveChangesAsync(ct);

        return ToResponse(user);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        await loginValidator.ValidateAndThrowAsync(request, ct);

        var user = await users.GetByEmailAsync(NormalizeEmail(request.Email), ct);
        if (user is null || !passwordHasher.Verify(user, request.Password))
        {
            throw new InvalidCredentialsException();
        }

        return ToResponse(user);
    }

    private AuthResponse ToResponse(User user)
    {
        var (token, expiresAtUtc) = tokenService.CreateToken(user);
        return new AuthResponse(user.Id, user.Email, user.DisplayName, token, expiresAtUtc);
    }

    // E-mails are stored lower-cased so lookups are case-insensitive on any database collation.
    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}
