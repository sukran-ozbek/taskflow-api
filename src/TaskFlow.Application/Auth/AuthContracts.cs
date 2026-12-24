namespace TaskFlow.Application.Auth;

public sealed record RegisterRequest(string Email, string DisplayName, string Password);

public sealed record LoginRequest(string Email, string Password);

public sealed record AuthResponse(Guid UserId, string Email, string DisplayName, string AccessToken, DateTime ExpiresAtUtc);
