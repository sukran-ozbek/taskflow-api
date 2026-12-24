using TaskFlow.Application.Abstractions;
using TaskFlow.Domain.Entities;
using IdentityHasher = Microsoft.AspNetCore.Identity.PasswordHasher<TaskFlow.Domain.Entities.User>;
using IdentityResult = Microsoft.AspNetCore.Identity.PasswordVerificationResult;

namespace TaskFlow.Infrastructure.Security;

/// <summary>
/// Wraps ASP.NET Core Identity's hasher (PBKDF2 with a per-user salt)
/// without pulling in the rest of Identity.
/// </summary>
internal sealed class PasswordHasher : IPasswordHasher
{
    private readonly IdentityHasher _inner = new();

    public string Hash(User user, string password) => _inner.HashPassword(user, password);

    public bool Verify(User user, string password) =>
        _inner.VerifyHashedPassword(user, user.PasswordHash, password) is IdentityResult.Success
            or IdentityResult.SuccessRehashNeeded;
}
