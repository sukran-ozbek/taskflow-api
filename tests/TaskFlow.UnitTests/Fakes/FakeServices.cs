using TaskFlow.Application.Abstractions;
using TaskFlow.Domain.Entities;

namespace TaskFlow.UnitTests.Fakes;

public sealed class FixedClock(DateTime utcNow) : IClock
{
    public DateTime UtcNow { get; set; } = utcNow;
}

public sealed class FakeCurrentUser(Guid userId) : ICurrentUser
{
    public Guid UserId { get; set; } = userId;
}

/// <summary>Reversible "hash" so tests can assert the password was never stored as plain text.</summary>
public sealed class FakePasswordHasher : IPasswordHasher
{
    public string Hash(User user, string password) => $"hashed::{password}";
    public bool Verify(User user, string password) => user.PasswordHash == $"hashed::{password}";
}

public sealed class FakeTokenService(IClock clock) : ITokenService
{
    public (string Token, DateTime ExpiresAtUtc) CreateToken(User user) =>
        ($"token-for-{user.Id}", clock.UtcNow.AddHours(1));
}
