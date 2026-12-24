using TaskFlow.Domain.Entities;

namespace TaskFlow.Application.Abstractions;

public interface IPasswordHasher
{
    string Hash(User user, string password);
    bool Verify(User user, string password);
}

public interface ITokenService
{
    (string Token, DateTime ExpiresAtUtc) CreateToken(User user);
}

/// <summary>The authenticated caller. Implemented in the API layer from the JWT claims.</summary>
public interface ICurrentUser
{
    Guid UserId { get; }
}
